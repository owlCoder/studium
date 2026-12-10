using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Results.TeamTask;

public sealed class TeamTaskError
{
    public string Code { get; } = string.Empty;
    public string Message { get; } = string.Empty;

    public TeamTaskError() { }
    public TeamTaskError(string code, string message)
    {
        Code = code;
        Message = message;

    }
}
