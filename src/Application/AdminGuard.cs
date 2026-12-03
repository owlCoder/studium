using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Access;

public static class AdminGuard
{
    public const string DeniedMessage = "Nemate pravo da menjate ovaj sadržaj.";

    public static bool CanManage(UserContext user) =>
        user.Role == UserRole.Administrator;
}
