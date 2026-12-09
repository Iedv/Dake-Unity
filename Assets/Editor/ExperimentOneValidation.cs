using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit editor preview and repeatable integration checks; never included in player builds.</summary>
[InitializeOnLoad]
public static class ExperimentOneValidation
{
    private const string Pending = "ExperimentOne.Validation.Pending";
    private const string Batch = "ExperimentOne.Validation.Batch";
    private static double readyAt;
    static ExperimentOneValidation()
    {
        if (SessionState.GetBool(Pending, false))
        {
            readyAt = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Resume;
        }
    }

    [MenuItem("Tools/实验一/预览优化界面")]
    public static void Preview()
    {
        if (EditorApplication.isPlaying) { OpenWorkbench(); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Start(false);
    }

    public static void RunBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Start(true);
    }
    private static void Start(bool batch)
    {
        SessionState.SetBool(Pending, true); SessionState.SetBool(Batch, batch);
        readyAt = EditorApplication.timeSinceStartup + 3;
        EditorApplication.update -= Resume; EditorApplication.update += Resume;
        EditorApplication.isPlaying = true;
    }
    private static void Resume()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < readyAt) return;
        EditorApplication.update -= Resume;
        SessionState.SetBool(Pending, false);
        bool batch = SessionState.GetBool(Batch, false);
        try
        {
            ExperimentOneWorkbench view = OpenWorkbench();
            if (!batch) return;
            Verify(view);
            Debug.Log("EXPERIMENT_ONE_VALIDATION_PASSED");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            if (batch) EditorApplication.Exit(1);
        }
    }
    private static T SceneObject<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>().First(x => x.gameObject.scene.IsValid());
    }
    private static ExperimentOneWorkbench OpenWorkbench()
    {
        SceneObject<UIManager>().OnLoginSuccess();
        SceneObject<ViewController>().buttons[1].onClick.Invoke();
        SceneObject<LabController>().buttons[1].onClick.Invoke();
        SceneObject<StartExp1>().BeginExperiment();
        return SceneObject<ExperimentOneWorkbench>();
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static bool VisibleText(ExperimentOneWorkbench view, string text)
    {
        return view.GetComponentsInChildren<Text>().Any(t => t.text.Contains(text));
    }
    private static void Verify(ExperimentOneWorkbench view)
    {
        ConsoleController terminal = SceneObject<ConsoleController>();
        FinishExp1 finish = SceneObject<FinishExp1>();
        Transform learning = view.transform.Find("Workbench/Learning");
        Action noAnswer = () => Require(!learning.GetComponentsInChildren<Text>().Any(t => t.text.Contains("443")), "No answer in learning panel before submission");
        Action<string> click = name => view.GetComponentsInChildren<Button>().Single(b => b.name == name).onClick.Invoke();
        Require(view.CompletedCount == 0 && !view.HasSubmitted, "Initial state");
        Require(!finish.submitButton.interactable, "Scan required before submitting");
        Require(!view.transform.Find("Workbench/Workspace/Topology/Target/443").gameObject.activeSelf, "Ports start hidden");
        Require(view.GetComponentsInChildren<Image>().Count(i => i.name == "DeviceIcon" && i.sprite != null) == 3, "Original device art");
        noAnswer();
        float width = view.WorkspaceWidth;
        float terminalWidth = ((RectTransform)terminal.scrollRect.transform).rect.width;
        click("收起");
        Require(view.TasksCollapsed && view.WorkspaceWidth > width, "Collapse expands workspace");
        Canvas.ForceUpdateCanvases();
        Require(((RectTransform)terminal.scrollRect.transform).rect.width > terminalWidth, "Terminal width grows");
        click("展开"); Require(!view.TasksCollapsed && view.WorkspaceWidth == width, "Expand restores workspace");
        terminal.SubmitCommand("nmap -sn 999.1.0.0/24");
        terminal.SubmitCommand("nmap -sn 10.0.0.0/24");
        terminal.SubmitCommand("nmap 192.168.1.3 extra");
        Require(view.CompletedCount == 0, "Invalid commands do not complete steps");
        foreach (string command in new[] { "ip addr", "nmap -sn 192.168.1.0/24", "nmap 192.168.1.3" })
        {
            for (int i = 0; i < 3; i++) { click("提示 1/3"); noAnswer(); }
            terminal.SubmitCommand(command); noAnswer();
        }
        Require(view.CompletedCount == 3 && VisibleText(view, "192.168.1.3"), "Command progress and target");
        Require(terminal.outputText.text.Contains("997 closed ports"), "Port count");
        Require(finish.submitButton.interactable && !view.HasSubmitted, "Submission ready");
        for (int i = 0; i < 3; i++) { click("提示 1/3"); noAnswer(); }
        foreach (string name in new[] { "22", "80", "443", "/24", "Host is up", "open" })
        { click(name); noAnswer(); }
        Require(VisibleText(view, "端口开放本身不代表存在漏洞"), "General principles");
        finish.answerInputField.text = ""; finish.submitButton.onClick.Invoke();
        Require(!view.HasSubmitted, "Empty answer does not unlock solution"); noAnswer();
        finish.answerInputField.text = "80"; finish.submitButton.onClick.Invoke();
        Require(view.HasSubmitted && VisibleText(view, "443/tcp"), "Submitted answer unlocks reasoning");
        click("443"); Require(VisibleText(view, "443 / HTTPS"), "Service explanation after submission");
        finish.answerInputField.text = "443"; finish.submitButton.onClick.Invoke();
        Require(finish.feedbackText.text.Contains("回答正确"), "Correct answer");
        view.gameObject.SetActive(false); view.gameObject.SetActive(true);
        Require(view.CompletedCount == 3 && view.HasSubmitted, "Reopening retains state");
        view.ResetExperiment();
        Require(view.CompletedCount == 0 && !view.HasSubmitted && !finish.submitButton.interactable, "Reset locks solution");
        noAnswer();
        terminal.SubmitCommand("nmap 192.168.1.3");
        Require(view.CompletedCount == 1 && !view.HasSubmitted, "Out-of-order scan marks only its own step"); noAnswer();
        SceneObject<StartExp1>().BeginExperiment();
        Require(Resources.FindObjectsOfTypeAll<ExperimentOneWorkbench>().Count(x => x.gameObject.scene.IsValid()) == 1, "No duplicate workbench");
        terminal.inputField.text = "ip addr"; click("执行");
        Require(view.CompletedCount == 1, "Execute button binding");
        terminal.SubmitCommand("clear");
        Require(view.CompletedCount == 1 && terminal.outputText.text.Length == 0, "Clear retains progress");
        Canvas.ForceUpdateCanvases();
        foreach (Text text in view.GetComponentsInChildren<Text>())
        {
            if (text == terminal.outputText || text == terminal.inputField.textComponent) continue;
            Require(text.preferredHeight <= text.rectTransform.rect.height + 2, "Text overflows vertically: " + text.text);
        }
        Debug.Log("Experiment-one checks: original sprites, collapse, commands, no premature answers, hints, submissions, lifecycle, reset, layout.");
    }
}
