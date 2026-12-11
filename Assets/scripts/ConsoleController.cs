using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System;
using System.Collections;

public class ConsoleController : MonoBehaviour
{
    // Preserve serialized names and the original scene references.
    public InputField inputField;
    public Text pathText;
    public Text outputText;
    public ScrollRect scrollRect;
    public RectTransform content;
    public Button minimizeButton;
    public Button closeButton;
    public GameObject commandPanel;
    public event Action<ExperimentOneCommandKind> CommandSucceeded;
    private const string CurrentPath = "root@kali:~# ";

    private void Start()
    {
        BindInput();
        if (minimizeButton != null) minimizeButton.onClick.AddListener(OnMinimizeButtonClick);
        if (closeButton != null) closeButton.onClick.AddListener(OnCloseButtonClick);
    }
    public void BindTerminal(InputField input, Text prompt, Text output, ScrollRect scroll, RectTransform body)
    {
        if (inputField != null) inputField.onEndEdit.RemoveListener(OnInputEndEdit);
        inputField = input; pathText = prompt; outputText = output; scrollRect = scroll; content = body;
        BindInput();
    }
    private void BindInput()
    {
        pathText.text = CurrentPath;
        inputField.onEndEdit.RemoveListener(OnInputEndEdit);
        inputField.onEndEdit.AddListener(OnInputEndEdit);
    }
    private void OnDestroy()
    {
        if (inputField != null) inputField.onEndEdit.RemoveListener(OnInputEndEdit);
        if (minimizeButton != null) minimizeButton.onClick.RemoveListener(OnMinimizeButtonClick);
        if (closeButton != null) closeButton.onClick.RemoveListener(OnCloseButtonClick);
    }
    private void OnInputEndEdit(string input)
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SubmitCommand(input);
    }
    public void SubmitCommand(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;
        if (input.Trim() == "clear") outputText.text = "";
        else
        {
            ExperimentOneSimulation.Result result = ExperimentOneSimulation.Execute(input);
            if (outputText.text.Length > 20000) outputText.text = "";
            outputText.text += CurrentPath + input + "\n" + result.Output + "\n\n";
            if (result.Kind != ExperimentOneCommandKind.None)
            {
                CommandSucceeded?.Invoke(result.Kind);
                string step = result.Kind == ExperimentOneCommandKind.LocalNetwork ? "ip addr" :
                    result.Kind == ExperimentOneCommandKind.HostDiscovery ? "nmap -sn <ip range>" : "nmap ip";
                StartCoroutine(SendStepTime("模拟端口扫描攻击", step));
            }
        }
        inputField.text = "";
        inputField.ActivateInputField();
        RefreshLayout(true);
    }
    public void RefreshLayout(bool scrollToBottom = false)
    {
        float position = scrollRect.verticalNormalizedPosition;
        Canvas.ForceUpdateCanvases();
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, outputText.preferredHeight + 20);
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = scrollToBottom ? 0f : position;
    }
    public void ResetTerminal()
    {
        outputText.text = "SIMULATED LAB / 本终端仅模拟实验命令，不执行真实网络扫描。\n输入 help 查看命令。\n\n";
        inputField.text = "";
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 100);
    }
    private void OnMinimizeButtonClick() { commandPanel.SetActive(false); }
    private void OnCloseButtonClick() { outputText.text = ""; inputField.text = ""; commandPanel.SetActive(false); }
    private IEnumerator SendStepTime(string experimentId, string stepName)
    {
        if (Application.isEditor && string.IsNullOrEmpty(GlobalState.CurrentUsername)) yield break;
        string json = JsonUtility.ToJson(new StepRecord { username = GlobalState.CurrentUsername, experimentId = experimentId, stepName = stepName });
        using (UnityWebRequest request = new UnityWebRequest("http://localhost:8081/api/record-step-time", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) Debug.LogWarning(request.error);
        }
    }
    [Serializable] private class StepRecord { public string username; public string experimentId; public string stepName; }
}
