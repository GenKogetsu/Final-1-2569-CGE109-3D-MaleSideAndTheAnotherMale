using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace MaleSide
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] GameObject home, nights;
        [SerializeField] Button newGame, continueGame, settings, quit, back;
        [FormerlySerializedAs("nightButtons"), SerializeField] Button[] sideButtons;
        [SerializeField] AudioSettingsCanvas audioSettings;
        [SerializeField] AudioManager audioManager;
        [SerializeField] TMP_Text progress;
        [SerializeField] string gameplayScene = "RefMap_Gameplay";
        [Header("UI Text")]
        [SerializeField] string unlockedSideFormat = "SIDE {0:00}\nUNLOCKED";
        [SerializeField] string lockedSideFormat = "SIDE {0:00}\nLOCKED";
        [SerializeField] string progressFormat = "{0} / {1} SIDES UNLOCKED";
        public const string ProgressKey = "MaleSide.HighestUnlockedSide";
        public static int PendingSide { get; private set; }
        public static int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey,1),1,ShiftTuning.FinalSide);
        void Awake()
        {
            Time.timeScale=1;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            newGame.onClick.AddListener(NewGame);
            continueGame.onClick.AddListener(ShowContinue);
            continueGame.onClick.AddListener(audioManager.PlayMenuConfirm);
            settings.onClick.AddListener(audioSettings.Open);
            quit.GetComponent<HoldToExit>().Completed.AddListener(Application.Quit);
            back.onClick.AddListener(ShowHome);
            back.onClick.AddListener(audioManager.PlayMenuConfirm);
            for(int i=0;i<sideButtons.Length;i++){int side=i+1;sideButtons[i].onClick.AddListener(()=>PlaySide(side));}
            ShowHome();
        }
        void Start()=>audioManager.ApplyState(ShiftStatus.Briefing);
        public void NewGame()=>PlaySide(1);
        public void ShowContinue()
        {
            home.SetActive(false);nights.SetActive(true);
            for(int i=0;i<sideButtons.Length;i++)
            {
                bool unlocked=i<HighestUnlocked;sideButtons[i].interactable=unlocked;
                sideButtons[i].GetComponentInChildren<TMP_Text>().text=string.Format(unlocked?unlockedSideFormat:lockedSideFormat,i+1);
            }
        }
        public void ShowHome()
        {
            home.SetActive(true);nights.SetActive(false);
            progress.text=string.Format(progressFormat,HighestUnlocked,ShiftTuning.FinalSide);
        }
        public void PlaySide(int side)
        {
            if(side<1 || side>HighestUnlocked)return;
            PendingSide=side;SceneManager.LoadScene(gameplayScene);
        }
        public static int ConsumeSide(){int side=PendingSide;PendingSide=0;return side;}
        public static void ReturnToMenu()
        {
            PendingSide=0;Time.timeScale=1;SceneManager.LoadScene("MainMenu");
        }
    }
}
