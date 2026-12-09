namespace CarRental.Api.Shared.Errors;

// Only for expected business errors. Do not wrap arbitrary SQL/network/programming errors.
public class BusinessException : Exception
{
    public string Code { get; }
    public int Status { get; }

    public BusinessException(string code, int status, Exception? innerException = null)
        : base(code, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (status is not (>= 400 and < 500) && status != 503)
            throw new ArgumentOutOfRangeException(nameof(status), "Business errors must use a 4xx or 503 status.");
        Code = ErrorCodes.Normalize(code);
        Status = status;
    }
}
