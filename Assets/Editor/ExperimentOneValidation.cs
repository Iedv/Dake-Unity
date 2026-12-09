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
        Require(view.CompletedCount == 0, "Initial progress");
        Require(!VisibleText(view, "22 / SSH"), "Ports must start hidden");
        terminal.SubmitCommand("nmap -sn 999.1.0.0/24");
        terminal.SubmitCommand("nmap -sn 10.0.0.0/24");
        terminal.SubmitCommand("nmap 192.168.1.3 extra");
        Require(view.CompletedCount == 0, "Invalid commands must not complete steps");
        terminal.SubmitCommand("ip addr");
        Require(view.CompletedCount == 1 && VisibleText(view, "192.168.1.2/24"), "Local address update");
        terminal.SubmitCommand("nmap -sn 192.168.1.0/24");
        Require(view.CompletedCount == 2 && VisibleText(view, "192.168.1.3"), "Discovery update");
        Require(!VisibleText(view, "22 / SSH"), "Discovery must not reveal ports");
        terminal.SubmitCommand("nmap 192.168.1.3");
        Require(view.CompletedCount == 3 && VisibleText(view, "22 / SSH"), "Port scan update");
        Require(terminal.outputText.text.Contains("997 closed ports"), "Port count");
        foreach (string name in new[] { "22 / SSH", "80 / HTTP", "443 / HTTPS", "/24", "Host is up", "open" })
            view.GetComponentsInChildren<Button>().Single(b => b.name == name).onClick.Invoke();
        Require(VisibleText(view, "端口开放本身不代表存在漏洞"), "Principle buttons");
        finish.answerInputField.text = "80"; finish.submitButton.onClick.Invoke();
        Require(finish.feedbackPanel.activeSelf && finish.feedbackText.text.Contains("https"), "Incorrect answer");
        finish.answerInputField.text = "443"; finish.submitButton.onClick.Invoke();
        Require(finish.feedbackText.text.Contains("回答正确"), "Correct answer");
        view.gameObject.SetActive(false); view.gameObject.SetActive(true);
        Require(view.CompletedCount == 3, "Reopening retains progress");
        view.ResetExperiment();
        Require(view.CompletedCount == 0 && !VisibleText(view, "22 / SSH") && !finish.feedbackPanel.activeSelf, "Reset");
        terminal.SubmitCommand("nmap 192.168.1.3");
        Require(view.CompletedCount == 1, "Out-of-order scan marks only its own step");
        SceneObject<StartExp1>().BeginExperiment();
        Require(Resources.FindObjectsOfTypeAll<ExperimentOneWorkbench>().Count(x => x.gameObject.scene.IsValid()) == 1, "No duplicate workbench");
        terminal.inputField.text = "ip addr";
        view.GetComponentsInChildren<Button>().Single(b => b.name == "执行").onClick.Invoke();
        Require(view.CompletedCount == 1, "Execute button binding");
        terminal.SubmitCommand("clear");
        Require(view.CompletedCount == 1 && terminal.outputText.text.Length == 0, "Clear retains progress");
        Canvas.ForceUpdateCanvases();
        foreach (Text text in view.GetComponentsInChildren<Text>())
        {
            if (text == terminal.outputText || text == terminal.inputField.textComponent) continue;
            Require(text.preferredHeight <= text.rectTransform.rect.height + 2, "Text overflows vertically: " + text.text);
        }
        Debug.Log("Experiment-one checks: commands, disclosure, principles, answers, lifecycle, reset, execute, text layout.");
    }
}
