using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Kogetsu.Library.Core;

namespace MaleSide
{
    [AutoStaticsCleanup]
    public sealed partial class MainMenuController : MonoBehaviour
    {
        [SerializeField] GameObject home;
        [SerializeField] Button newGame, continueGame, settings, quit, back;
        [SerializeField] AudioSettingsCanvas audioSettings;
        [SerializeField] AudioManager audioManager;
        [SerializeField] TMP_Text progress;
        [SerializeField] string gameplayScene = "GamePlay";
        [Header("UI Text")]
        [SerializeField] string progressFormat = "{0} / {1} SIDES UNLOCKED";
        public const string ProgressKey = "MaleSide.HighestUnlockedSide";
        public static int PendingSide { get; private set; }
        public static int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey,1),1,SideTuning.FinalSide);
        void Awake()
        {
            Time.timeScale=1;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            newGame.onClick.AddListener(NewGame);
            continueGame.onClick.AddListener(ContinueGame);
            settings.onClick.AddListener(OpenSettings);
            back.onClick.AddListener(ReturnHome);
            quit.GetComponent<HoldToExit>().Completed.AddListener(BasicSceneEffectController.Instance.OutGame);
            ShowHome();
        }
        void Start()=>audioManager.ApplyState(SideStatus.Briefing);
        void OpenSettings()
        {
            home.SetActive(false);
            audioSettings.Open();
        }
        void ReturnHome()
        {
            ShowHome();
            settings.Select();
        }
        public void NewGame() 
        { 
            AchievementToast.ResetRun(); 
            PlaySide(1); 
        }
        public void ContinueGame() => PlaySide(HighestUnlocked);
        public void ShowHome()
        {
            home.SetActive(true);
            progress.text=string.Format(progressFormat,HighestUnlocked,SideTuning.FinalSide);
        }
        public void PlaySide(int side)
        {
            if(side<1 || side>HighestUnlocked)return;
            PendingSide=side;
            BasicSceneEffectController.Instance.LoadScene(gameplayScene);
        }
        public static int ConsumeSide(){int side=PendingSide;PendingSide=0;return side;}
        public static void ReturnToMenu()
        {
            PendingSide=0;
            Time.timeScale=1;
            BasicSceneEffectController.Instance.LoadScene("MainMenu");
        }
    }
}

