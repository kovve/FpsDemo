using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Unity.FPS.UI
{
    [RequireComponent(typeof(Button))]
    public class ReplayLastRoundButton : MonoBehaviour
    {
        Button m_Button;

        void Awake()
        {
            m_Button = GetComponent<Button>();
        }

        void Start()
        {
            m_Button.interactable = RoundReplaySession.HasReplay;
        }

        public void LoadLastReplay()
        {
            if (!RoundReplaySession.TryBeginPlayback())
                return;

            Time.timeScale = 1f;
            SceneManager.LoadScene(RoundReplaySession.LastReplay.SourceSceneName);
        }
    }
}
