using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Materials;

public sealed class MaterialResult<TValue>
{
    private MaterialResult(bool isSuccess, TValue value, MaterialError error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TValue Value { get; }
    public MaterialError Error { get; }

    public static MaterialResult<TValue> Success(TValue value) => new(true, value, new MaterialError());

    //Za neuspeh se eksplicitno prosledjuje bezbedan prazan objekat odgovarajuceg tipa.
    public static MaterialResult<TValue> Failure(string code, string message, TValue fallback) => new(false, fallback, new MaterialError(code, message));
}
