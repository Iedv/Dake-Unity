using UnityEngine;
using UnityEngine.UI;

public class StartExp2 : MonoBehaviour
{
    public GameObject scenePanel;
    public Button startExperimentButton;
    public GameObject[] gameObjectsToShow;
    [SerializeField] private string apiBaseUrl = "http://localhost:8081";

    private void Awake()
    {
        Exp2Session.Reset(null);
        Exp2Api.BaseUrl = apiBaseUrl;
    }

    private void Start()
    {
        foreach (var obj in gameObjectsToShow) obj.SetActive(false);
        startExperimentButton.onClick.AddListener(OnStartExperimentButtonClicked);
    }

    private void OnStartExperimentButtonClicked()
    {
        Exp2Session.EnsureUser(GlobalState.CurrentUsername);
        if (Exp2Session.IsSaving) { Exp2Api.ShowPrompt("正在保存，请稍候。"); return; }
        startExperimentButton.interactable = false;
        StartCoroutine(Exp2Api.Post("record-experiment-time", "startTime", null, response =>
        {
            startExperimentButton.interactable = true;
            if (!response.Succeeded) { Exp2Api.ShowPrompt(response.message); return; }
            Exp2Session.ConfirmStart(response.experimentState);
            scenePanel.SetActive(false);
            foreach (var obj in gameObjectsToShow) obj.SetActive(true);
            var console = FindObjectOfType<SnortDetectionConsoleController>();
            if (console != null) console.ShowRules();
            if (Exp2Session.Completed)
                Exp2Api.ShowPrompt("本实验已有完成记录，可以继续查看规则和模拟结果；不会重复计分。");
        }));
    }
}
