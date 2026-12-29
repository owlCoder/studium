using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Announcements;

namespace Application.Announcements;


public static class AnnouncementStateLabels
{
    public static string For(AnnouncementState state) => state switch
    {
        AnnouncementState.Draft => "Nacrt",
        AnnouncementState.Published => "Objavljeno",
        AnnouncementState.Withdrawn => "Povučeno",
        _ => string.Empty
    };

    
    public static bool TryParse(string text, out AnnouncementState state)
    {

        switch (text.Trim().ToLowerInvariant())
        {
            case "nacrt":
            case "draft":
                state = AnnouncementState.Draft;
                return true;
            case "objavljeno":
            case "published":
                state = AnnouncementState.Published;
                return true;
            case "povuceno":
            case "povučeno":
            case "withdrawn":
                state = AnnouncementState.Withdrawn;
                return true;
            default:
                state = default;
                return false;
        }
    }


}
