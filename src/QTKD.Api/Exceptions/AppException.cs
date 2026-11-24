namespace QTKD.Api.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    protected AppException(int statusCode, string title, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message)
        : base(StatusCodes.Status404NotFound, "Không tìm thấy", message) { }
}

public class BadRequestException : AppException
{
    public BadRequestException(string message)
        : base(StatusCodes.Status400BadRequest, "Yêu cầu không hợp lệ", message) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message)
        : base(StatusCodes.Status409Conflict, "Xung đột dữ liệu", message) { }
}

public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message)
        : base(StatusCodes.Status422UnprocessableEntity, "Vi phạm quy tắc nghiệp vụ", message) { }
}
