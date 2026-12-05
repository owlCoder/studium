using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Courses;

public sealed record DeactivateCourseCommand(Guid CourseId, bool Confirmed);
