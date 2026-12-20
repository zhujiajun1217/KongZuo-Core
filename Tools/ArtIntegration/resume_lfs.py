from pathlib import Path
import json,hashlib,urllib.request,urllib.parse,concurrent.futures,time,os,threading
base=Path.cwd();backup=base/"Backup/Integration-20261219-225709"
items=json.loads((backup/"lfs-hydration.json").read_text(encoding="utf-8"))["pending"]
cache=base/".git/lfs/objects";chunks=base/".git/lfs/tmp/ArtIntegrationChunks";chunks.mkdir(parents=True,exist_ok=True)
commit="aa381c7970e1efbd59d26132b5e2623d5dd08cb3"
jobs=[];segment=1024*1024
for item in items:
    oid=item["oid"];dest=cache/oid[:2]/oid[2:4]/oid
    if dest.is_file() and dest.stat().st_size==item["size"]:continue
    folder=chunks/oid;folder.mkdir(exist_ok=True)
    for start in range(0,item["size"],segment):
        jobs.append((item,start,min(item["size"]-1,start+segment-1)))
print("SEGMENT_DOWNLOAD_PID "+str(os.getpid())+" segments="+str(len(jobs)),flush=True)
def fetch(job):
    item,start,end=job;path=chunks/item["oid"]/str(start)
    if path.is_file() and path.stat().st_size==end-start+1:return True
    url="https://media.githubusercontent.com/media/zhujiajun1217/KongZuo-Core/"+commit+"/"+urllib.parse.quote(item["path"])
    for attempt in range(2):
        try:
            began=time.monotonic()
            request=urllib.request.Request(url,headers={"Range":"bytes="+str(start)+"-"+str(end)})
            with urllib.request.urlopen(request,timeout=25) as response,path.open("wb") as output:
                if response.status!=206:raise ValueError("Range not accepted")
                expected="bytes "+str(start)+"-"+str(end)+"/"+str(item["size"])
                if response.headers.get("Content-Range")!=expected:raise ValueError("Unexpected range")
                while True:
                    data=response.read(65536)
                    if not data:break
                    output.write(data)
                    if time.monotonic()-began>100:raise TimeoutError("Segment exceeded time budget")
            if path.stat().st_size!=end-start+1:raise ValueError("Short segment")
            return True
        except Exception as error:
            if attempt==1:
                print("SEGMENT_FAILED "+item["path"]+" start="+str(start)+" "+str(error),flush=True)
                return False
with concurrent.futures.ThreadPoolExecutor(max_workers=16) as pool:
    futures=[pool.submit(fetch,job) for job in jobs]
    done=0
    for future in concurrent.futures.as_completed(futures):
        future.result();done+=1
        if done%20==0 or done==len(jobs):print("SEGMENTS_DONE "+str(done)+"/"+str(len(jobs)),flush=True)
results=[]
for item in items:
    oid=item["oid"];dest=cache/oid[:2]/oid[2:4]/oid
    try:
        if not(dest.is_file() and dest.stat().st_size==item["size"]):
            dest.parent.mkdir(parents=True,exist_ok=True);temp=chunks/(oid+".assembled")
            digest=hashlib.sha256()
            with temp.open("wb") as output:
                for start in range(0,item["size"],segment):
                    part=chunks/oid/str(start)
                    if not part.is_file() or part.stat().st_size!=min(segment,item["size"]-start):raise ValueError("Missing segment "+str(start))
                    data=part.read_bytes();digest.update(data);output.write(data)
            if digest.hexdigest()!=oid:raise ValueError("SHA-256 mismatch")
            temp.replace(dest)
        results.append({"path":item["path"],"ok":True,"bytes":item["size"]})
    except Exception as error:
        results.append({"path":item["path"],"ok":False,"error":str(error)})
(backup/"lfs-download.json").write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps({"success":sum(x["ok"] for x in results),"failed":sum(not x["ok"] for x in results)}),flush=True)

from pathlib import Path
import json,re,hashlib,shutil
base=Path.cwd();backup=base/"Backup/Integration-20261219-225709"
m=json.loads((backup/"manifest.json").read_text(encoding="utf-8"))
caches=[base/".git/lfs/objects",base.parent/"KongZuoCore art02/.git/lfs/objects"]
report={"hydrated":[],"pending":[]}
for item in m["copied"]:
    p=base/item["path"]
    if not p.is_file() or p.stat().st_size>1024:continue
    pointer=p.read_bytes()
    if not pointer.startswith(b"version https://git-lfs.github.com/spec/v1"):continue
    oid=re.search(rb"sha256:([0-9a-f]+)",pointer).group(1).decode()
    size=int(re.search(rb"size (\d+)",pointer).group(1))
    available=[c/oid[:2]/oid[2:4]/oid for c in caches if (c/oid[:2]/oid[2:4]/oid).is_file()]
    if not available:
        report["pending"].append({"path":item["path"],"oid":oid,"size":size});continue
    original=available[0]
    assert original.stat().st_size==size and hashlib.sha256(original.read_bytes()).hexdigest()==oid
    dest=backup/"lfs-pointers"/item["path"];dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(pointer)
    shutil.copyfile(original,p)
    report["hydrated"].append({"path":item["path"],"oid":oid,"size":size})
(backup/"lfs-hydration.json").write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps({"hydrated":len(report["hydrated"]),"pending":len(report["pending"]),"bytes":sum(x["size"] for x in report["hydrated"])}))
