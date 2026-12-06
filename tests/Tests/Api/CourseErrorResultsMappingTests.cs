
using Api.Courses;
using Application.Courses;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace Tests.Api;

[TestFixture]
public sealed class CourseErrorResultsMappingTests
{
    [TestCase(CourseErrorCodes.CourseNotFound, StatusCodes.Status404NotFound)]
    [TestCase(CourseErrorCodes.QueryTooLong, StatusCodes.Status400BadRequest)]
    [TestCase(CourseErrorCodes.RequestCancelled, 499)]
    [TestCase(CourseErrorCodes.CoursesUnavailable, StatusCodes.Status500InternalServerError)]
    public void CourseErrorResults_MapsExistingErrors(string errorCode, int expectedStatusCode)
    {
        var result = CourseErrorResults.From(errorCode);

        Assert.That(GetStatusCode(result), Is.EqualTo(expectedStatusCode));
    }

    [TestCase(UpdateCourseErrorCodes.CourseNotFound, StatusCodes.Status404NotFound)]
    [TestCase(UpdateCourseErrorCodes.DuplicateCourseCode, StatusCodes.Status409Conflict)]
    [TestCase(UpdateCourseErrorCodes.CourseCodeLocked, StatusCodes.Status409Conflict)]
    [TestCase(UpdateCourseErrorCodes.InvalidCourseData, StatusCodes.Status400BadRequest)]
    [TestCase(UpdateCourseErrorCodes.CoursesUnavailable, StatusCodes.Status500InternalServerError)]
    [TestCase(UpdateCourseErrorCodes.RequestCancelled, 499)]
    [TestCase("UnknownError", StatusCodes.Status500InternalServerError)]
    public void CourseUpdateErrorResults_MapsUpdateErrors(string errorCode, int expectedStatusCode)
    {
        var result = CourseUpdateErrorResults.From(errorCode);

        Assert.That(GetStatusCode(result), Is.EqualTo(expectedStatusCode));
    }

    private static int GetStatusCode(IResult result)
    {
        Assert.That(result, Is.InstanceOf<IStatusCodeHttpResult>());
        return ((IStatusCodeHttpResult)result).StatusCode ?? StatusCodes.Status200OK;
    }
}
