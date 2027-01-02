using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Courses;

internal class CreateCourseErrorCodes
{
    public const string InvalidCourseData = "InvalidCourseData";

    public const string DuplicateCourseCode = "DuplicateCourseCode";

    public const string DuplicateCourseId = "DuplicateCourseId";

    public const string CourseStorageInvalid = "CourseStorageInvalid";

    public const string CourseStorageUnavailable = "CourseStorageUnavailable";

    public const string RequestCancelled = "RequestCancelled";
}
