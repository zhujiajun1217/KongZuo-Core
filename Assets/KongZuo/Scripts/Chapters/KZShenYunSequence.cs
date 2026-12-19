using System.Collections;
using UnityEngine;

namespace KongZuo
{
    // Sampled by both the story director and the rehearsal scene.
    internal static class KZShenYunSequence
    {
        internal static void Frame(Camera camera, Vector3 eye, Vector3 target, float fov)
        {
            if (!camera) return;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
            camera.fieldOfView = fov;
        }

        static IEnumerator Cross(KZShenYun actor, Camera camera, Vector3 start, Vector3 end,
            Vector3 eye, float speed, float fov)
        {
            float distance = Vector3.Distance(start, end);
            float duration = distance / speed;
            Vector3 facing = Vector3.ProjectOnPlane(end - start, Vector3.up);
            if (facing.sqrMagnitude > .0001f) actor.transform.rotation = Quaternion.LookRotation(facing);
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                float fraction = time / duration;
                actor.transform.position = Vector3.Lerp(start, end, fraction);
                // One step cycle lasts half a second. Match the shortened lower limbs.
                actor.Pose("Walk", fraction * distance * .5f / KZShenYun.Stride);
                Frame(camera, eye, actor.transform.position + Vector3.up * .99f, fov);
                yield return null;
            }
            actor.transform.position = end;
        }

        internal static IEnumerator Echo(KZShenYun actor, Camera camera, Transform[] route,
            Transform[] heads, GameObject key, bool story)
        {
            Vector3 seat = route[6].position;
            actor.BindKey(null, seat);
            if (key) key.SetActive(false);
            Vector3 start = route[0].position;
            Vector3 lip = route[1].position;
            Vector3 steps = route[2].position;
            Vector3 walk = route[5].position;

            yield return Cross(actor, camera, start, lip,
                new Vector3(2.8f, 1.98f, 3.42f), 1.4f, 38f);

            // The old route points sit above the five 18 cm risers. Use the top
            // surfaces of the wooden treads rather than interpolating the old heights.
            Vector3 stairEye = new Vector3(5.42f, 1.41f, 2.88f);
            for (float time = 0; time < 1.67f; time += Time.deltaTime)
            {
                float progress = time / 1.67f;
                float step = progress * 5;
                float down = Mathf.Floor(step) + Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(.35f, .91f, Mathf.Repeat(step, 1)));
                Vector3 position = new Vector3(steps.x, Mathf.Max(0, .938f - down * .18f - .038f * Mathf.Clamp01(down - 4f)),
                    route[4].position.z + 2.11f - 2.45f * progress);
                actor.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
                actor.Pose("Walk", step * .25f);
                Frame(camera, stairEye, position + Vector3.up * .93f, 42);
                yield return null;
            }

            Vector3 aisle = new Vector3(steps.x - 1.16f, seat.y, walk.z + .16f);
            Vector3 aisleEye = seat + new Vector3(3.52f, 2.21f, 4.64f);
            yield return Cross(actor, camera, aisle, walk, aisleEye, 1.61f, 33f);
            Vector3 stoppingPoint = seat + Vector3.forward * KZShenYun.SeatStart;
            yield return Cross(actor, camera, walk, stoppingPoint, aisleEye, .87f, 30f);
            actor.transform.SetPositionAndRotation(seat, Quaternion.identity);
            if (story) KZHud.ShowToast("穿戏服的女子在一排七座前停下，缓缓坐了下去……", 3f);

            bool turned = false;
            bool taken = false;
            for (float t = 0; t < KZShenYun.LastFrame; t += Time.deltaTime)
            {
                actor.Pose("Seat07", t);
                actor.transform.position = seat + Vector3.up * (.28f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.15f, KZShenYun.SeatFrame, t)));
                actor.FitLargeSeat(Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.15f,KZShenYun.SeatFrame,t)));
                if (t < 2.94f)
                {
                    float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.15f, 2.52f, t));
                    Frame(camera, seat + new Vector3(-1.25f, 1.46f, 1.94f),
                        seat + new Vector3(0, 1.21f - .23f * drop, .26f), 39);
                }
                else
                {
                    if (!turned)
                    {
                        turned = true;
                        if (heads != null)
                            foreach (Transform head in heads)
                                if (head) KZAudienceFit.BeginTurn(head, seat + Vector3.up * 1.24f);
                        if (story) KZHud.ShowToast("所有观众同时转头看向她。她伸手，做出取钥匙的动作。", 3f);
                    }
                    if (t < 4.33f)
                        Frame(camera, seat + new Vector3(.63f, 1.16f, 1.15f),
                            seat + new Vector3(.13f, .89f, .10f), 34);
                    else
                        Frame(camera, seat + new Vector3(.38f, 1.35f, 1.32f),
                            seat + new Vector3(0, 1.13f, .10f), 35);
                }
                if (!taken && t >= KZShenYun.Pickup)
                {
                    taken = true;
                    if (story) KZAudioFeedback.PlayCue(KZSoundCue.Key);
                }
                yield return null;
            }
            actor.Pose("Seat07", KZShenYun.LastFrame);
            actor.transform.position = seat + Vector3.up * .28f;
            actor.FitLargeSeat(1f);
            if (key) key.SetActive(false);
        }

        // The latch occupies the centre of the panel. Place the hands on the clear timber to its south.
        internal static IEnumerator Knock(KZShenYun actor, Camera camera, Transform door, AudioSource sound)
        {
            Vector3 panel = new Vector3(9.805f, 0f, 12.66f);
            if (door) panel += door.position - new Vector3(10, 1.1f, 12.55f);
            actor.transform.SetPositionAndRotation(panel - Vector3.right * KZShenYun.DoorDistance,
                Quaternion.Euler(0, 90, 0));
            int[] hits = KZShenYun.DoorHits;
            float[] pitches = { .98f, 1.09f, 1.02f, .91f, .96f };
            float[] levels = { .88f, .71f, .82f, 1f, .94f };
            int next = 0;
            for (float time = 0; time < 2.52f; time += Time.deltaTime)
            {
                // Sample the instant of contact even if the display skips over it.
                float poseTime = time;
                while (next < hits.Length && time * 60f >= hits[next])
                {
                    if (sound && sound.clip)
                    {
                        sound.pitch = pitches[next];
                        sound.PlayOneShot(sound.clip, levels[next]);
                    }
                    poseTime = hits[next] / 60f;
                    next++;
                }
                actor.Pose("EastKnock", poseTime);
                Frame(camera, panel + new Vector3(-.07f, 1.49f, -1.28f),
                    panel + new Vector3(-.214f, 1.42f, 0), 35);
                yield return null;
            }
        }
    }
}
