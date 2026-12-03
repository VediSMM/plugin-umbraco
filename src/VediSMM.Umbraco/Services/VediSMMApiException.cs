namespace VediSMM.Umbraco.Services;

public sealed class VediSMMApiException : Exception
{
    public VediSMMApiException(int status, string problemCode)
        : base($"VediSMM rejected the request (HTTP {status}).")
    {
        ProblemCode = problemCode;
    }

    public string ProblemCode { get; }
}
