using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace KongZuo
{
    // A separate rehearsal in the real theatre. Does not create a game session.
    public sealed class KZShenYunPreview : MonoBehaviour
    {
        [SerializeField] Vector3[] echoPoints;
        Camera view;
        KZShenYun actor;
        Transform[] route;
        Transform door;
        GameObject key;
        GameObject reality;
        GameObject echo;
        AudioSource wood;
        int shot;

        void Start()
        {
            GameObject theatre = Instantiate(Resources.Load<GameObject>("KZMainlineTheatre"));
            reality = theatre.transform.Find("Reality2004").gameObject;
            echo = theatre.transform.Find("Echo1992").gameObject;
            foreach (Transform item in echo.GetComponentsInChildren<Transform>(true))
                if (item.name == "K_EastLockedWorkDoor") { door = item; break; }

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.44f, .42f, .38f);
            view = gameObject.AddComponent<Camera>();
            view.nearClipPlane = .025f;
            view.farClipPlane = 75;
            gameObject.AddComponent<AudioListener>();
            var fill = new GameObject("排练补光").AddComponent<Light>();
            fill.transform.SetParent(view.transform, false);
            fill.transform.localPosition = new Vector3(-.42f, .58f, 0);
            fill.type = LightType.Point;
            fill.range = 7;
            fill.intensity = 2.3f;
            fill.color = new Color(1f, .87f, .77f);
            wood = gameObject.AddComponent<AudioSource>();
            wood.clip = Resources.Load<AudioClip>("ShenYun/KnockWood");
            wood.playOnAwake = false;
            route = new Transform[echoPoints.Length];
            for (int i = 0; i < route.Length; i++)
            {
                route[i] = new GameObject("ECHO0" + i).transform;
                route[i].position = echoPoints[i];
            }
            key = new GameObject("SeatKey");
            actor = new GameObject("沈芸").AddComponent<KZShenYun>();
            if (actor.Prepare()) Play(1);
        }

        void Update()
        {
            if (!actor || shot == 0) return;
            if (Input.GetKeyDown(KeyCode.Alpha1)) Play(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Play(2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Play(3);
            if (Input.GetKeyDown(KeyCode.R)) Play(shot);
        }

        void Play(int id)
        {
            StopAllCoroutines();
            wood.Stop();
            shot = id;
            reality.SetActive(id == 2);
            echo.SetActive(id != 2);
            key.SetActive(false);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            while (true)
            {
                if (shot == 1)
                    yield return KZShenYunSequence.Knock(actor, view, door, wood);
                else if (shot == 2)
                {
                    Vector3 seat = route[6].position + KZShenYun.SeatOffset;
                    actor.transform.SetPositionAndRotation(seat, Quaternion.identity);
                    KZShenYunSequence.Frame(view, seat + new Vector3(-.66f, 1.64f, -.86f),
                        seat + Vector3.up * 1.25f, 43);
                    actor.Pose("Seat07", KZShenYun.SeatFrame);
                    yield break;
                }
                else
                    yield return KZShenYunSequence.Echo(actor, view, route, null, key, false);
                yield return new WaitForSeconds(.72f);
            }
        }
    }
}
