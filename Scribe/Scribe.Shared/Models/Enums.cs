namespace Scribe.Shared.Models;

public enum AgentStatus
{
    Available = 0,
    Active = 1,
    Blocked = 2,
    Error = 3
}

public enum ReleaseType
{
    Major = 0,
    Minor = 1,
    Custom = 2
}

public enum OperationStatus
{
    Scheduled = 0,
    Running = 1,
    Completed = 2,
    Failed = 3,
    Stopped = 4
}

public enum StepStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Blocked = 3,
    Failed = 4,
    Skipped = 5
}

public enum LogLevel
{
    Debug = 0,
    Info = 1,
    Warning = 2,
    Error = 3
}
