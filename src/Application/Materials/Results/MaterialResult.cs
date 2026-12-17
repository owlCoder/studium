using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Materials;

public sealed class MaterialResult
{
    private MaterialResult(bool isSuccess, MaterialError error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public MaterialError Error { get; }

    public static MaterialResult Success() => new(true, new MaterialError());
    public static MaterialResult Failure(string code, string message) => new(false, new MaterialError(code, message));
}
