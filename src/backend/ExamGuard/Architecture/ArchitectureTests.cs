using API;
using FluentAssertions;
using NetArchTest.Rules;
using System.Reflection;

namespace Architecture
{
    public class ArchitectureTests
    {
        private const string ApplicationNamespace = "Application";
        private const string DomainNamespace = "Domain";
        private const string InfrastructureNamespace = "Infrastructure";
        private const string APINamespace = "API";



        [Fact]
        public void Domain_Should_HasNoDependencies()
        {
            // arrange
            Assembly assembly = typeof(Domain.AssemblyReference).Assembly;
            string[] otherProjectsNameSpaces = [ApplicationNamespace, InfrastructureNamespace, APINamespace];
            //act
            var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(otherProjectsNameSpaces).GetResult();

            //assert
            result.IsSuccessful.Should().BeTrue();

        }
        [Fact]
        public void Application_Should_HasNoDependencyOn_API_Infrastructure()
        {
            //arrange
            Assembly assembly = typeof(Application.AssemblyReference).Assembly;
            string[] otherProjectsNameSpaces = [InfrastructureNamespace,  APINamespace];

            //act
            var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(otherProjectsNameSpaces).GetResult();
            //assert
            result.IsSuccessful.Should().BeTrue();

        }
        [Fact]
        public void Infrastructure_Should_HasNoDependencyOn_API()
        {
            //arrange
            Assembly assembly = typeof(Infrastructure.AssemblyReference).Assembly;
            string[] otherProjectsNameSpaces = [APINamespace];

            //act
            var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(otherProjectsNameSpaces).GetResult();
            //assert
            result.IsSuccessful.Should().BeTrue();

        }
        [Fact]
        public void API_ProgramClass_ShouldHasDependencyOnApplicationInfrastructureAndNotInDomain()
        {
            //arrange
            Assembly assembly = typeof(API.AssemblyReference).Assembly;
            string[] otherProjectsNameSpacesDependOn = [InfrastructureNamespace, ApplicationNamespace];
            string[] otherProjectsNameSpacesNotDependOn = [DomainNamespace];
              
            //act
            var testResultOfDependency = Types.InAssembly(assembly)
            .That()
            .HaveName(nameof(Program)) 
            .Should()
            .HaveDependencyOnAll(otherProjectsNameSpacesDependOn)
            .GetResult();

            var testResultOfNotDependency = Types.InAssembly(assembly)
            .That()
            .HaveName(nameof(Program)) 
            .ShouldNot()
            .HaveDependencyOnAll(otherProjectsNameSpacesNotDependOn)
            .GetResult();

            //assert
            testResultOfDependency.IsSuccessful.Should().BeTrue();
            testResultOfNotDependency.IsSuccessful.Should().BeTrue();

        }

        [Fact]
        public void Controllers_Should_AlwaysDependOn_ApplicationAndDomain()
        {
            // Arrange
            var assembly = typeof(API.AssemblyReference).Assembly;
            string[] requiredNamespaces = [ApplicationNamespace, DomainNamespace];

            // Act - Filter only types in the Controllers namespace
            var result = Types.InAssembly(assembly)
                .That()
                .ResideInNamespaceContaining("Controllers")
                .Should()
                .HaveDependencyOnAll(requiredNamespaces)
                .GetResult();

            // Assert
            result.IsSuccessful.Should().BeTrue();
        }

        [Fact]
        public void RequestHandlers_Should_EndWithHandler()
        {
            var assembly = typeof(Application.AssemblyReference).Assembly;

            var result = Types.InAssembly(assembly)
                .That()
                .ImplementInterface(typeof(MediatR.IRequestHandler<,>))
                .Or()
                .ImplementInterface(typeof(MediatR.IRequestHandler<>))
                .Should()
                .HaveNameEndingWith("Handler")
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                because: $"all handlers should end with 'Handler', failing: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }

        [Fact]
        public void NotificationHandlers_Should_EndWithHandler()
        {
            var assembly = typeof(Application.AssemblyReference).Assembly;

            var result = Types.InAssembly(assembly)
                .That()
                .ImplementInterface(typeof(MediatR.INotificationHandler<>))
                .Should()
                .HaveNameEndingWith("Handler")
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                because: $"all notification handlers should end with 'Handler', failing: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }

        [Fact]
        public void Validators_Should_EndWithValidator()
        {
            var assembly = typeof(Application.AssemblyReference).Assembly;

            var result = Types.InAssembly(assembly)
                .That()
                .Inherit(typeof(FluentValidation.AbstractValidator<>))
                .Should()
                .HaveNameEndingWith("Validator")
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                because: $"all validators should end with 'Validator', failing: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }

        [Fact]
        public void Controllers_Should_EndWithController_AndInheritControllerBase()
        {
            var assembly = typeof(API.AssemblyReference).Assembly;

            var result = Types.InAssembly(assembly)
                .That()
                .ResideInNamespaceContaining("Controllers")
                .And()
                .AreClasses()
                .Should()
                .HaveNameEndingWith("Controller")
                .And()
                .Inherit(typeof(Microsoft.AspNetCore.Mvc.ControllerBase))
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                because: $"all controllers should end with 'Controller' and inherit ControllerBase, failing: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }

        [Fact]
        public void Repositories_InInfrastructure_Should_EndWithRepository()
        {
            var assembly = typeof(Infrastructure.AssemblyReference).Assembly;

            var result = Types.InAssembly(assembly)
                .That()
                .ResideInNamespaceContaining("Repositories")
                .And()
                .AreClasses()
                .And()
                .DoNotHaveName("UnitOfWork")
                .Should()
                .HaveNameEndingWith("Repository")
                .Or()
                .HaveNameStartingWith("Repository")
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                because: $"repository classes should follow naming convention, failing: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }

    }

}
