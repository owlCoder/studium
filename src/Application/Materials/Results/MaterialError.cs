using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Materials;

public sealed class MaterialError
{
    public MaterialError() { }
    public MaterialError(string code, string message)
    {
        Code = code;
        Message = message;
    }
    public string Code { get; } = string.Empty;
    public string Message { get; } = string.Empty;
}
