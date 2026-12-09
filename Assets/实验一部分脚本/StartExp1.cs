using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;

public class StartExp1 : MonoBehaviour
{
    public GameObject scenePanel; // 场景Panel
    public Button startExperimentButton; // 开始实验按钮
    public GameObject[] gameObjectsToShow; // 需要显示的游戏物体数组

    public ConsoleController consoleController;
    public Font workbenchFont;
    public Sprite kaliSprite;
    public Sprite switchSprite;
    public Sprite targetSprite;
    private ExperimentOneWorkbench workbench;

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

    private void OnStartExperimentButtonClicked() { BeginExperiment(); }

    private void OnDestroy()
    {
        if (startExperimentButton != null)
            startExperimentButton.onClick.RemoveListener(OnStartExperimentButtonClicked);
    }

    public void BeginExperiment()
    {
        if (consoleController == null || GetComponent<FinishExp1>() == null)
        {
            Debug.LogError("Experiment one requires its terminal and submission references.", this);
            return;
        }
        // 隐藏场景Panel
        scenePanel.SetActive(false);

        // The integrated workbench replaces the old floating terminal and PC shortcut.
        foreach (var obj in gameObjectsToShow)
        {
            obj.SetActive(false);
        }

        if (workbench == null)
        {
            GameObject root = new GameObject("ExperimentOneWorkbench", typeof(RectTransform));
            root.layer = scenePanel.layer;
            root.transform.SetParent(scenePanel.transform.parent, false);
            workbench = root.AddComponent<ExperimentOneWorkbench>();
            workbench.Initialize(consoleController, GetComponent<FinishExp1>(), workbenchFont,
                kaliSprite, switchSprite, targetSprite);
        }
        else
        {
            workbench.gameObject.SetActive(true);
            workbench.ResetExperiment();
        }
        workbench.transform.SetAsLastSibling();
        StartCoroutine(SendExperimentStartTime());
    }

    private IEnumerator SendExperimentStartTime()
    {
        if (Application.isEditor && string.IsNullOrEmpty(GlobalState.CurrentUsername)) yield break;
        // 构造JSON数据
        string jsonData = "{\"username\":\"" + GlobalState.CurrentUsername + "\",\"experimentType\":\"timing\",\"experimentId\":\"模拟端口扫描攻击\",\"timeType\":\"startTime\"}";
        Debug.Log("Sending JSON: " + jsonData);

        // 创建UnityWebRequest对象
        using (UnityWebRequest request = new UnityWebRequest("http://localhost:8081/api/record-experiment-time", "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // 发送请求并等待响应
            yield return request.SendWebRequest();

            // 处理响应
            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("Error: " + request.error);
            }
            else
            {
                Debug.Log("Response: " + request.downloadHandler.text);
                var response = JsonUtility.FromJson<Response>(request.downloadHandler.text);
                Debug.Log("Status: " + response.status + ", Message: " + response.message);
            }
        }
    }

    [System.Serializable]
    private class Response
    {
        public string status;
        public string message;
    }
}
