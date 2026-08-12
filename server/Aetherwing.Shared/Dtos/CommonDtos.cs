namespace Aetherwing.Shared.Dtos;

/// <summary>统一响应包。code=0 成功，非0为业务错误码。</summary>
public class ApiResponse<T>
{
    public int Code { get; set; }
    public string Message { get; set; } = "ok";
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data) => new() { Code = 0, Data = data };
    public static ApiResponse<T> Fail(int code, string message) => new() { Code = code, Message = message };
}

public static class ErrorCodes
{
    public const int InvalidRequest = 1000;
    public const int Unauthorized = 1001;
    public const int NotFound = 1002;
    public const int UsernameTaken = 2001;
    public const int WrongCredentials = 2002;
    public const int NameTaken = 2101;
    public const int CharacterLimit = 2102;
    public const int NotEnoughGold = 2201;
    public const int NotEnoughStatPoints = 2202;
    public const int LevelTooLow = 2203;
    public const int ItemNotUsable = 2301;
    public const int InventoryFull = 2302;
    public const int QuestUnavailable = 2401;
    public const int QuestNotComplete = 2402;
    public const int SkillAlreadyLearned = 2501;
    public const int PetNotFound = 2601;
    public const int PetNotEvolvable = 2602;
    public const int MorphNotActive = 2701;
    public const int FashionAlreadyOwned = 2801;
    public const int FashionNotOwned = 2802;
    public const int CaptureUnavailable = 2901;
    public const int BattleSessionNotFound = 2951;
    public const int BattleInvalidAction = 2952;
}
