using UnityEngine;
using UnityEngine.UI;

public class StartExp4 : MonoBehaviour
{
    public GameObject scenePanel;          // 场景Panel
    public Button startExperimentButton;   // 开始实验按钮
    public GameObject[] gameObjectsToShow; // 需要显示的游戏物体数组

    private void Awake()
    {
        Exp4Session.Reset(null);
        Exp4Api.BaseUrl = "http://localhost:8081";
    }

    private void Start()
    {
        // 初始化时隐藏所有需要显示的游戏物体
        foreach (var obj in gameObjectsToShow)
        {
            obj.SetActive(false);
        }

        // 绑定按钮点击事件
        startExperimentButton.onClick.AddListener(OnStartExperimentButtonClicked);
    }

    private void OnStartExperimentButtonClicked()
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);
        if (Exp4Session.IsSaving)
        {
            Exp4Api.ShowPrompt("正在保存，请稍候。");
            return;
        }

        // 必须等待开始记录保存成功后再进入实验
        startExperimentButton.interactable = false;
        StartCoroutine(Exp4Api.Post("record-experiment-time", "startTime", null, response =>
        {
            startExperimentButton.interactable = true;
            if (!response.Succeeded)
            {
                Exp4Api.ShowPrompt(response.message);
                return;
            }

            Exp4Session.ConfirmStart(response.experimentState);
            scenePanel.SetActive(false);
            foreach (var obj in gameObjectsToShow) obj.SetActive(true);

            var detection = FindObjectOfType<SqlDetection>();
            if (detection != null) detection.ShowRules();

            if (Exp4Session.Completed)
                Exp4Api.ShowPrompt("本实验已有完成记录，可以继续查看规则和模拟结果；不会重复计分。");
        }));
    }
}
