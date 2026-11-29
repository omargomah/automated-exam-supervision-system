using Domain.Interfaces;
using Domain.Shared;
using Domain.ValueObjects;

namespace Domain.Entities
{
    public class Student : Entity, IAggregateRoot
    {
        private readonly List<ExamSeatAssignment> _examSeatAssignments = new();
        private readonly List<CameraAlert> _cameraAlerts = new();

        private Student() : base(Guid.NewGuid()) { }

        private Student(Guid id, string fName, string lName, string studentCode, MediaFile imageUrl) : base(id)
        {
            FName = fName;
            LName = lName;
            StudentCode = studentCode;
            ImageUrl = imageUrl;
        }

        public string FName { get; private set; } = string.Empty;
        public string LName { get; private set; } = string.Empty;
        public string StudentCode { get; private set; } = string.Empty;
        public MediaFile ImageUrl { get; private set; } = null!;

        public string FullName => $"{FName} {LName}".Trim();

        public IReadOnlyCollection<ExamSeatAssignment> ExamSeatAssignments => _examSeatAssignments.AsReadOnly();
        public IReadOnlyCollection<CameraAlert> CameraAlerts => _cameraAlerts.AsReadOnly();

        public static Result<Student> Create(string fName, string lName, string studentCode, MediaFile imageUrl, Guid? id = null)
        {
            if (string.IsNullOrWhiteSpace(fName))
            {
                return Result.Failure<Student>(Error.Create("Student.FirstNameEmpty", "First name cannot be empty."));
            }

            fName = fName.Trim();

            if (fName.Length > Constants.Student.FirstNameMaxLength)
            {
                return Result.Failure<Student>(Error.Create(
                    "Student.FirstNameTooLong",
                    $"First name cannot exceed {Constants.Student.FirstNameMaxLength} characters."));
            }

            if (string.IsNullOrWhiteSpace(lName))
            {
                return Result.Failure<Student>(Error.Create("Student.LastNameEmpty", "Last name cannot be empty."));
            }

            lName = lName.Trim();

            if (lName.Length > Constants.Student.LastNameMaxLength)
            {
                return Result.Failure<Student>(Error.Create(
                    "Student.LastNameTooLong",
                    $"Last name cannot exceed {Constants.Student.LastNameMaxLength} characters."));
            }

            var studentCodeResult = ValidateStudentCode(studentCode);
            if (studentCodeResult.IsFail)
            {
                return Result.Failure<Student>(studentCodeResult.Error!);
            }

            if (imageUrl is null)
            {
                return Result.Failure<Student>(Error.Create("Student.ImageUrlNull", "Image cannot be null."));
            }

            return Result.Success(new Student(id ?? Guid.NewGuid(), fName, lName, studentCodeResult.Value!, imageUrl));
        }

        public static Result<Student> Create(string fName, string lName, string studentCode, string imageUrl, string imagePublicId, Guid? id = null)
        {
            var imageResult = MediaFile.Create(imageUrl, imagePublicId);
           
            if (imageResult.IsFail)
                return Result.Failure<Student>(imageResult.Error!);

            return Create(fName, lName, studentCode, imageResult.Value!, id);
        }

        public Result UpdateProfile(string fName, string lName, MediaFile imageUrl)
        {
            if (string.IsNullOrWhiteSpace(fName))
            {
                return Result.Failure(Error.Create("Student.FirstNameEmpty", "First name cannot be empty."));
            }

            fName = fName.Trim();

            if (fName.Length > Constants.Student.FirstNameMaxLength)
            {
                return Result.Failure(Error.Create(
                    "Student.FirstNameTooLong",
                    $"First name cannot exceed {Constants.Student.FirstNameMaxLength} characters."));
            }

            if (string.IsNullOrWhiteSpace(lName))
            {
                return Result.Failure(Error.Create("Student.LastNameEmpty", "Last name cannot be empty."));
            }

            lName = lName.Trim();

            if (lName.Length > Constants.Student.LastNameMaxLength)
            {
                return Result.Failure(Error.Create(
                    "Student.LastNameTooLong",
                    $"Last name cannot exceed {Constants.Student.LastNameMaxLength} characters."));
            }

            if (imageUrl is null)
            {
                return Result.Failure(Error.Create("Student.ImageUrlNull", "Image cannot be null."));
            }

            FName = fName;
            LName = lName;
            ImageUrl = imageUrl;

            return Result.Success();
        }

        public Result UpdateProfile(string fName, string lName, string imageUrl, string imagePublicId)
        {
            var imageResult = MediaFile.Create(imageUrl, imagePublicId);
            if (imageResult.IsFail)
            {
                return Result.Failure(imageResult.Error!);
            }

            return UpdateProfile(fName, lName, imageResult.Value!);
        }

        public Result UpdateStudentCode(string studentCode)
        {
            var studentCodeResult = ValidateStudentCode(studentCode);
            if (studentCodeResult.IsFail)
            {
                return Result.Failure(studentCodeResult.Error!);
            }

            StudentCode = studentCodeResult.Value!;
            return Result.Success();
        }

        private static Result<string> ValidateStudentCode(string studentCode)
        {
            if (string.IsNullOrWhiteSpace(studentCode))
            {
                return Result.Failure<string>(Error.Create(
                    "Student.StudentCodeEmpty",
                    "Student code cannot be empty."));
            }

            studentCode = studentCode.Trim();

            if (studentCode.Length > Constants.Student.StudentCodeMaxLength)
            {
                return Result.Failure<string>(Error.Create(
                    "Student.StudentCodeTooLong",
                    $"Student code cannot exceed {Constants.Student.StudentCodeMaxLength} characters."));
            }

            if (!studentCode.All(char.IsAsciiDigit))
            {
                return Result.Failure<string>(Error.Create(
                    "Student.StudentCodeInvalidFormat",
                    "Student code must contain integers only."));
            }

            return Result.Success(studentCode);
        }
    }
}
