using Domain.Common;

namespace Domain.Topics;

/// <summary>
/// Broj raspoloživih dodela projektne teme (ST-022): najveći broj timova koji
/// mogu istovremeno imati istu temu odobrenu. Neispravna vrednost se ne
/// signalizira izuzetkom, već neuspešnim <see cref="Result{T}"/>.
/// </summary>
public sealed class TopicCapacity
{
    private TopicCapacity(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<TopicCapacity> TryCreate(int value)
    {
        if (value < 1)
        {
            return Result<TopicCapacity>.Failure("Broj raspoloživih dodela teme mora biti najmanje 1");
        }

        return Result<TopicCapacity>.Success(new TopicCapacity(value));
    }
}
