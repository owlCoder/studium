using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Results.TeamTask;

public sealed class TeamTaskResult<TValue>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TValue Value { get; }
    public TeamTaskError Error { get; }

    
    private TeamTaskResult(bool isSuccess, TValue value, TeamTaskError error)
    {
        IsSuccess= isSuccess;
        Value= value;
        Error= error;
    }

    public static TeamTaskResult<TValue> Success(TValue value) => new(true, value, new TeamTaskError());

    // Za neuspeh se eksplicitno prosledjuje bezbedan prazan objekat odgovarajuceg tipa.
    public static TeamTaskResult<TValue> Failure(string code, string message, TValue fallback) => new(false, fallback, new TeamTaskError(code, message));
}
