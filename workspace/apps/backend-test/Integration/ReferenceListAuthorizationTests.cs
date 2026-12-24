using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using NUnit.Framework;
using Workspace.Backend.Controllers;

namespace Workspace.Backend.Test.Integration;

/// <summary>
/// The test host has no authentication, so the role rules are checked on the attributes themselves:
/// every signed-in role may read the lists, only an admin may change them.
/// </summary>
[TestFixture]
public class ReferenceListAuthorizationTests
{
    private static readonly Type[] Controllers = { typeof(SubjectsController), typeof(TeachersController) };

    private static string? RolesOf(Type controller, string action) =>
        controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance)!
            .GetCustomAttribute<AuthorizeAttribute>()?.Roles;

    [TestCaseSource(nameof(Controllers))]
    public void Reading_IsOpenToEverySignedInRole(Type controller)
    {
        RolesOf(controller, "GetAll").Should().Be("admin,contributor,viewer");
    }

    [TestCaseSource(nameof(Controllers))]
    public void Changing_IsForAdminsOnly(Type controller)
    {
        foreach (var action in new[] { "Add", "Rename", "Archive", "Restore" })
            RolesOf(controller, action).Should().Be("admin", because: $"{controller.Name}.{action} changes the list");
    }
}
