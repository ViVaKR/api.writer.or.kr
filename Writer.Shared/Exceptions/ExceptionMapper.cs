using Microsoft.AspNetCore.Http;
using Writer.Core.EnumTypes;

namespace Writer.Shared.Exceptions;

public static class ExceptionMapper
{
    public static (RsCode Code, string Message) Map(Exception ex) => ex switch
    {
        // 1. 명시적 비즈니스 예외
        WriterException vex => (vex.Code, vex.Message),

        // 2. 요청 자체 문제 (업로드 한도 초과 413 등)
        BadHttpRequestException bhe => (
            Enum.IsDefined(typeof(RsCode), bhe.StatusCode) ? (RsCode)bhe.StatusCode : RsCode.BadRequest, "요청이 올바르지 않거나 너무 큽니다."
        ),

        // 3. 토큰 디코딩 실패 (Base64 형식 오류)
        FormatException => (RsCode.BadRequest, "잘못된 토큰 형식입니다. 잠시 후 다시 요청 부탁합니다."),

        // 4. 토큰 만료 / 무효
        _ when ex.Message.Contains("Invalid token", StringComparison.OrdinalIgnoreCase)
            => (RsCode.BadRequest, "토큰이 만료되었거나 유효하지 않습니다."),

        // 5. 인증/조회
        UnauthorizedAccessException => (RsCode.Unauthorized, "인증이 유효하지 않습니다."),
        KeyNotFoundException or FileNotFoundException
            => (RsCode.NotFound, "요청하신 데이터를 찾을 수 없습니다."),

        // 6. 그 외는 모두 500 (InvalidOperationException 포함: 프레임워크 오류를 409로 숨기지 않음)
        _ => (RsCode.Error, "서버 내부 오류가 발생했습니다.")
    };
}
