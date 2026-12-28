namespace Writer.Shared.Constants;

public class UploadSize
{
    public const int KB = 1024;
    public const int MB = 1024 * KB;
    public const int GB = 1024 * MB;

    public const int Avatar = 2 * MB; // 아바타
    public const int Image = 10 * MB; // 일반 이미지
    public const int File = 50 * MB; // 일반 파일
    public const int Audio = 100 * MB; // 오디오
    public const int Document = 20 * MB; // 문서
    public const int Video = 1 * GB; // 영상 (관리자)
}
