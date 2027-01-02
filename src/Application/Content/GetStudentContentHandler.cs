using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Groups;
using Domain.Entities;

namespace Application.Content;

public record GetStudentContentQuery(Guid StudentId, Guid CourseId);

public class GetStudentContentHandler
{
    private readonly IContentReader _contentReader;
    private readonly IStudentGroupReader _studentGroupReader;
    private readonly Application.ContentAudience.IContentVisibility? _visibility;

    // Priča LP: IContentVisibility je opcioni; bez njega ponasanje je isto kao ranije.
    public GetStudentContentHandler(
        IContentReader contentReader,
        IStudentGroupReader studentGroupReader,
        Application.ContentAudience.IContentVisibility? visibility = null)
    {
        _contentReader = contentReader;
        _studentGroupReader = studentGroupReader;
        _visibility = visibility;
    }

    public async Task<IReadOnlyList<CourseContent>> Handle(GetStudentContentQuery request, CancellationToken cancellationToken)
    {
        var allCourseContent = await _contentReader.GetByCourseAsync(request.CourseId, cancellationToken);
        var studentActiveGroupIds = await _studentGroupReader.GetActiveGroupIdsForStudentAsync(request.StudentId, cancellationToken);

        
        var filteredContent = allCourseContent.Where(content =>
            content.TargetGroupId == null ||
            studentActiveGroupIds.Contains(content.TargetGroupId.Value)
        ).ToList();

        if (_visibility != null && filteredContent.Count > 0)
        {
            // Priča LP: dodatno se primenjuje ciljna publika (ST-020) po aktivnom članstvu studenta.
            var visibleIds = (await _visibility.FilterVisibleAsync(
                filteredContent.Select(c => c.Id),
                request.StudentId,
                cancellationToken)).ToHashSet();

            filteredContent = filteredContent.Where(c => visibleIds.Contains(c.Id)).ToList();
        }

        return filteredContent;
    }
}