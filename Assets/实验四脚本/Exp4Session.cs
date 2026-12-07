public static class Exp4Session
{
    public const string ExperimentId = "检测sql注入攻击";
    public const string DetectionStep = "sql detection";

    public static string Username { get; private set; }
    public static bool Started { get; private set; }
    public static bool DetectionSaved { get; private set; }
    public static bool Completed { get; private set; }
    public static bool IsSaving { get; set; }

    public static void Reset(string username)
    {
        Username = username;
        Started = DetectionSaved = Completed = IsSaving = false;
    }

    public static void EnsureUser(string username)
    {
        if (Username != username) Reset(username);
    }

    public static void ConfirmStart(string serverState)
    {
        Started = true;
        DetectionSaved = serverState == "detected" || serverState == "completed";
        Completed = serverState == "completed";
    }

    public static void ConfirmDetection()
    {
        if (Started) DetectionSaved = true;
    }

    public static void ConfirmCompletion()
    {
        if (Started && DetectionSaved) Completed = true;
    }

    public static string DetectionBlockReason()
    {
        if (IsSaving) return "正在保存，请稍候。";
        if (!Started) return "请先开始实验。";
        return null;
    }

    public static string HintBlockReason()
    {
        if (IsSaving) return "正在保存，请稍候。";
        if (!Started) return "请先开始实验。";
        return null;
    }

    public static string SubmissionBlockReason()
    {
        if (IsSaving) return "正在保存，请稍候。";
        if (!Started) return "请先开始实验。";
        if (Completed) return "本实验已完成，记录已保存。";
        if (!DetectionSaved) return "请先成功检测一次注入攻击，并保存检测记录后再提交答案。";
        return null;
    }
}
