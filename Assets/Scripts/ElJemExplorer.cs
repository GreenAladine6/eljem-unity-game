using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElJem
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ElJemExplorer : MonoBehaviour
    {
        public ElJemSite roman;
        public ElJemSite present;
        public Camera eye;

        private static bool nextComparisonStartsPresent;
        private CharacterController body;
        private ElJemSite current;
        private int destination;
        private float yaw;
        private float pitch;
        private float vertical;
        private GUIStyle heading;
        private GUIStyle paragraph;
        private bool? requestedState;
        private const float PanelWidth = 372f;
        private bool Comparing => roman != null && present != null;

        private void Start()
        {
            body = GetComponent<CharacterController>();
            ChooseState(roman == null || Comparing && nextComparisonStartsPresent);
            SetCursor(false);
#if UNITY_STANDALONE
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-eljem-smoke-test") >= 0)
                StartCoroutine(SmokeTest());
#endif
        }

        private void ChooseState(bool showPresent)
        {
            ElJemSite requested = showPresent ? present : roman;
            if (requested == null)
            {
                SceneManager.LoadScene(showPresent ? "PresentDay_ElJem" : "Roman_ElJem");
                return;
            }

            if (current == requested)
                return;

            if (roman != null)
                roman.gameObject.SetActive(!showPresent);
            if (present != null)
                present.gameObject.SetActive(showPresent);
            current = requested;
            current.Prepare();
            MoveTo(0);
        }

        private void MoveTo(int index)
        {
            destination = index;
            WalkDestination place = current.destinations[index];
            current.ShowDestination(place);
            Vector3 direction = current.transform.TransformDirection(place.facing);
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            pitch = 0f;
            vertical = 0f;
            body.enabled = false;
            transform.SetPositionAndRotation(current.transform.TransformPoint(place.floor) + Vector3.up * .12f,
                                             Quaternion.Euler(0f, yaw, 0f));
            eye.transform.localRotation = Quaternion.identity;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (requestedState.HasValue)
            {
                ChooseState(requestedState.Value);
                requestedState = null;
            }
            if (current == null)
                return;
            if (Input.GetKeyDown(KeyCode.Escape))
                SetCursor(false);
            if (Input.GetKeyDown(KeyCode.R))
                MoveTo(destination);

            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (!captured && Input.GetMouseButtonDown(0))
            {
                Vector3 pos = Input.mousePosition;
                if (pos.x > PanelWidth + 32f || Screen.height - pos.y > PanelHeight + 16f)
                    SetCursor(true);
            }

            float x = 0f, z = 0f;
            if (captured)
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.2f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.2f, -83f, 83f);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                z = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            }
            Vector3 movement = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f);
            vertical = body.isGrounded && vertical < 0f ? -1.4f : Mathf.Max(-28f, vertical - 14f * Time.deltaTime);
            body.Move((movement * 3.1f + Vector3.up * vertical) * Time.deltaTime);
            if (transform.position.y < -12f)
                MoveTo(destination);
        }

        private static void SetCursor(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }

        private float PanelHeight => 223f + 30f * current.destinations.Length + (Comparing ? 0f : 30f);

        private void OnGUI()
        {
            if (current == null)
                return;
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                paragraph = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            }
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                GUI.Label(new Rect(18, 12, 460, 25), current.Title + "   ·   WASD move   ·   Esc menu   ·   R reset");
                GUI.Label(new Rect(Screen.width * .5f - 5, Screen.height * .5f - 10, 20, 20), "+");
                return;
            }

            GUILayout.BeginArea(new Rect(16, 16, PanelWidth, PanelHeight), GUI.skin.box);
            GUILayout.Label(current.Title, heading);
            GUILayout.Label(current.Description, paragraph, GUILayout.Height(59f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Roman period", GUILayout.Height(29f)))
                requestedState = false;
            if (GUILayout.Button("Present day", GUILayout.Height(29f)))
                requestedState = true;
            GUILayout.EndHorizontal();
            if (!Comparing && GUILayout.Button("Open comparison", GUILayout.Height(26f)))
            {
                nextComparisonStartsPresent = current.presentDay;
                SceneManager.LoadScene("Historical_Comparison");
            }

            GUILayout.Space(4);
            for (int i = 0; i < current.destinations.Length; i++)
            {
                if (GUILayout.Button(current.destinations[i].name, GUILayout.Height(26f)))
                    MoveTo(i);
            }
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Resume walking", GUILayout.Height(29f)))
                SetCursor(true);
            if (GUILayout.Button("Reset camera", GUILayout.Height(29f)))
                MoveTo(destination);
            GUILayout.EndHorizontal();
            GUILayout.Label("Click to capture the mouse  ·  Esc to release", paragraph);
            GUILayout.EndArea();
        }

#if UNITY_STANDALONE
        private IEnumerator SmokeTest()
        {
            yield return null;
            if (!Comparing)
            {
                Application.Quit(2);
                yield break;
            }
            foreach (bool state in new[] {false, true})
            {
                ChooseState(state);
                for (int i = 0; i < current.destinations.Length; i++)
                {
                    MoveTo(i);
                    yield return null;
                    Vector3 floor = current.transform.TransformPoint(current.destinations[i].floor);
                    if (!Physics.Raycast(floor + Vector3.up * .35f, Vector3.down, out RaycastHit hit, .75f, 1) ||
                        Mathf.Abs(hit.point.y - floor.y) > .12f || roman.gameObject.activeSelf == present.gameObject.activeSelf)
                    {
                        Debug.LogError("ELJEM smoke test failed at " + current.Title + " / " + current.destinations[i].name);
                        Application.Quit(3);
                        yield break;
                    }
                    Vector3 start = transform.position;
                    body.Move(transform.forward * .32f);
                    Vector3 displacement = transform.position - start;
                    displacement.y = 0f;
                    if (displacement.magnitude < .22f)
                    {
                        Debug.LogError("ELJEM movement blocked at " + current.Title + " / " + current.destinations[i].name);
                        Application.Quit(4);
                        yield break;
                    }
                }
            }
            MoveTo(0);
            Debug.Log("ELJEM PLAY SMOKE PASSED");
            Application.Quit(0);
        }
#endif
    }
}
