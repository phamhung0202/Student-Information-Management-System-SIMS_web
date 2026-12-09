using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Utils;
using SIMS.Application.Validators;
using SIMS.Core.Constants;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;

namespace SIMS.Application.Services;

public class AdminService : IAdminActions
{
    private readonly IStudentRepository _studentRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ILecturerRepository _lecturerRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ISemesterRepository _semesterRepository;
    private readonly IClassRepository _classRepository;
    private readonly IUserAccountRepository _userAccountRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IDashboardRepository _dashboardRepository;
    private readonly IValidator<CreateStudentDto> _studentValidator;
    private readonly IValidator<CreateCourseDto> _courseValidator;
    private readonly IValidator<CreateLecturerDto> _lecturerValidator;
    private readonly IValidator<CreateEnrollmentDto> _enrollmentValidator;
    private readonly IValidator<CreateSemesterDto> _semesterValidator;

    public AdminService(
        IStudentRepository studentRepository,
        ICourseRepository courseRepository,
        ILecturerRepository lecturerRepository,
        IEnrollmentRepository enrollmentRepository,
        ISemesterRepository semesterRepository,
        IClassRepository classRepository,
        IUserAccountRepository userAccountRepository,
        IPasswordHasherService passwordHasher,
        IDashboardRepository dashboardRepository,
        IValidator<CreateStudentDto> studentValidator,
        IValidator<CreateCourseDto> courseValidator,
        IValidator<CreateLecturerDto> lecturerValidator,
        IValidator<CreateEnrollmentDto> enrollmentValidator,
        IValidator<CreateSemesterDto> semesterValidator)
    {
        _studentRepository = studentRepository;
        _courseRepository = courseRepository;
        _lecturerRepository = lecturerRepository;
        _enrollmentRepository = enrollmentRepository;
        _semesterRepository = semesterRepository;
        _classRepository = classRepository;
        _userAccountRepository = userAccountRepository;
        _passwordHasher = passwordHasher;
        _dashboardRepository = dashboardRepository;
        _studentValidator = studentValidator;
        _courseValidator = courseValidator;
        _lecturerValidator = lecturerValidator;
        _enrollmentValidator = enrollmentValidator;
        _semesterValidator = semesterValidator;
    }

    #region Students
    public async Task<PagedResultDto<StudentDto>> GetStudentsPagedAsync(
        string? searchTerm,
        string? academicProgram,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var (items, totalCount) = await _studentRepository.GetPagedAsync(
            searchTerm, academicProgram, sortBy, isDescending, pageNumber, pageSize);

        var dtos = items.Select(s => new StudentDto
        {
            PersonId = s.PersonId,
            FullName = s.FullName,
            Email = s.Email,
            StudentNumber = s.StudentNumber,
            AcademicProgram = s.AcademicProgram,
            EnrolledCoursesCount = s.Enrollments.Count,
            HasUserAccount = s.UserAccount != null,
            Username = s.UserAccount?.Username
        });

        return new PagedResultDto<StudentDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<StudentDto?> GetStudentByIdAsync(int id)
    {
        var s = await _studentRepository.GetByIdAsync(id);
        if (s == null) return null;

        return new StudentDto
        {
            PersonId = s.PersonId,
            FullName = s.FullName,
            Email = s.Email,
            StudentNumber = s.StudentNumber,
            AcademicProgram = s.AcademicProgram,
            EnrolledCoursesCount = s.Enrollments.Count,
            HasUserAccount = s.UserAccount != null,
            Username = s.UserAccount?.Username
        };
    }

    public async Task<StudentDto> RegisterStudentAsync(CreateStudentDto dto)
    {
        var validation = _studentValidator.Validate(dto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        // 1. Auto-generate Student Number (BSxxxx) if not manually supplied
        string studentNumber;
        if (!string.IsNullOrWhiteSpace(dto.StudentNumber))
        {
            studentNumber = dto.StudentNumber.Trim().ToUpperInvariant();
            if (await _studentRepository.StudentNumberExistsAsync(studentNumber))
                throw new InvalidOperationException($"Student ID '{studentNumber}' already exists.");
        }
        else
        {
            var maxCode = await _studentRepository.GetMaxStudentNumberAsync("BS");
            var currentSeq = AccountGenerationUtils.ExtractSequenceNumber(maxCode, "BS");
            var nextSeq = currentSeq + 1;
            studentNumber = AccountGenerationUtils.FormatNextCode("BS", nextSeq);

            // Double check uniqueness loop (safety)
            while (await _studentRepository.StudentNumberExistsAsync(studentNumber))
            {
                nextSeq++;
                studentNumber = AccountGenerationUtils.FormatNextCode("BS", nextSeq);
            }
        }

        // 2. Auto-generate school email ([first_name][first_letter_of_last_name][code]@btec.edu.vn) if not manually supplied
        string email;
        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            email = dto.Email.Trim().ToLowerInvariant();
            if (await _studentRepository.EmailExistsAsync(email))
                throw new InvalidOperationException($"Email '{email}' is already in use.");
        }
        else
        {
            var baseEmail = AccountGenerationUtils.GenerateBtecEmail(dto.FullName, studentNumber);
            email = baseEmail;
            var counter = 1;
            while (await _studentRepository.EmailExistsAsync(email) || await _userAccountRepository.UsernameExistsAsync(email))
            {
                var prefix = baseEmail.Substring(0, baseEmail.IndexOf('@'));
                email = $"{prefix}{counter}@btec.edu.vn";
                counter++;
            }
        }

        var student = new Student
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            StudentNumber = studentNumber,
            AcademicProgram = dto.AcademicProgram.Trim()
        };

        await _studentRepository.AddAsync(student);

        // 3. Automatically provision corresponding UserAccount with Temporary Password = Student Number
        var temporaryPassword = studentNumber; // e.g. "BS0001"

        var userAccount = new UserAccount
        {
            PersonId = student.PersonId,
            Username = email, // Email serves as the login username
            Role = "Student",
            IsActive = true
        };
        userAccount.PasswordHash = _passwordHasher.HashPassword(userAccount, temporaryPassword);

        await _userAccountRepository.AddAsync(userAccount);

        return new StudentDto
        {
            PersonId = student.PersonId,
            FullName = student.FullName,
            Email = student.Email,
            StudentNumber = student.StudentNumber,
            AcademicProgram = student.AcademicProgram,
            EnrolledCoursesCount = 0,
            HasUserAccount = true,
            Username = userAccount.Username,
            GeneratedPassword = temporaryPassword
        };
    }

    public async Task<StudentDto> UpdateStudentAsync(int id, UpdateStudentDto dto)
    {
        var student = await _studentRepository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Student with ID {id} was not found.");

        student.FullName = dto.FullName.Trim();
        student.AcademicProgram = dto.AcademicProgram.Trim();

        await _studentRepository.UpdateAsync(student);

        return new StudentDto
        {
            PersonId = student.PersonId,
            FullName = student.FullName,
            Email = student.Email,
            StudentNumber = student.StudentNumber,
            AcademicProgram = student.AcademicProgram,
            EnrolledCoursesCount = student.Enrollments.Count,
            HasUserAccount = student.UserAccount != null,
            Username = student.UserAccount?.Username
        };
    }

    public async Task<bool> DeleteStudentAsync(int id)
    {
        var student = await _studentRepository.GetByIdAsync(id);
        if (student == null) return false;

        await _studentRepository.DeleteAsync(student);
        return true;
    }
    #endregion

    #region Courses
    public async Task<PagedResultDto<CourseDto>> GetCoursesPagedAsync(
        string? searchTerm,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var (items, totalCount) = await _courseRepository.GetPagedAsync(
            searchTerm, sortBy, isDescending, pageNumber, pageSize);

        var dtos = items.Select(c => new CourseDto
        {
            CourseId = c.CourseId,
            CourseName = c.CourseName,
            CourseCode = c.CourseCode,
            Major = c.Major,
            LecturerId = c.LecturerId,
            LecturerName = c.Lecturer?.FullName,
            EnrolledStudentsCount = c.Enrollments.Count
        });

        return new PagedResultDto<CourseDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<CourseDto?> GetCourseByIdAsync(int id)
    {
        var c = await _courseRepository.GetByIdAsync(id);
        if (c == null) return null;

        return new CourseDto
        {
            CourseId = c.CourseId,
            CourseName = c.CourseName,
            CourseCode = c.CourseCode,
            Major = c.Major,
            LecturerId = c.LecturerId,
            LecturerName = c.Lecturer?.FullName,
            EnrolledStudentsCount = c.Enrollments.Count
        };
    }

    public async Task<CourseDto> CreateCourseAsync(CreateCourseDto dto)
    {
        var validation = _courseValidator.Validate(dto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        if (await _courseRepository.CourseCodeExistsAsync(dto.CourseCode))
            throw new InvalidOperationException($"Course code '{dto.CourseCode}' already exists.");

        var course = new Course
        {
            CourseName = dto.CourseName.Trim(),
            CourseCode = dto.CourseCode.Trim().ToUpper(),
            Major = string.IsNullOrWhiteSpace(dto.Major) ? StandardMajors.SoftwareEngineering : dto.Major.Trim(),
            LecturerId = dto.LecturerId
        };

        await _courseRepository.AddAsync(course);

        return new CourseDto
        {
            CourseId = course.CourseId,
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Major = course.Major,
            LecturerId = course.LecturerId,
            EnrolledStudentsCount = 0
        };
    }

    public async Task<CourseDto> UpdateCourseAsync(int id, UpdateCourseDto dto)
    {
        var course = await _courseRepository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Course with ID {id} was not found.");

        if (await _courseRepository.CourseCodeExistsAsync(dto.CourseCode, id))
            throw new InvalidOperationException($"Course code '{dto.CourseCode}' already exists.");

        course.CourseName = dto.CourseName.Trim();
        course.CourseCode = dto.CourseCode.Trim().ToUpper();
        if (!string.IsNullOrWhiteSpace(dto.Major))
        {
            course.Major = dto.Major.Trim();
        }
        course.LecturerId = dto.LecturerId;

        await _courseRepository.UpdateAsync(course);

        return new CourseDto
        {
            CourseId = course.CourseId,
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Major = course.Major,
            LecturerId = course.LecturerId,
            EnrolledStudentsCount = course.Enrollments.Count
        };
    }

    public async Task<bool> DeleteCourseAsync(int id)
    {
        var course = await _courseRepository.GetByIdAsync(id);
        if (course == null) return false;

        await _courseRepository.DeleteAsync(course);
        return true;
    }
    #endregion

    #region Lecturers
    public async Task<PagedResultDto<LecturerDto>> GetLecturersPagedAsync(
        string? searchTerm,
        string? department,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var (items, totalCount) = await _lecturerRepository.GetPagedAsync(
            searchTerm, department, sortBy, isDescending, pageNumber, pageSize);

        var dtos = items.Select(l => new LecturerDto
        {
            PersonId = l.PersonId,
            FullName = l.FullName,
            Email = l.Email,
            StaffNumber = l.StaffNumber,
            Department = l.Department,
            AssignedCoursesCount = l.Courses.Count,
            AssignedCourses = l.Courses.Select(c => new CourseDto
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                CourseCode = c.CourseCode,
                LecturerId = c.LecturerId,
                LecturerName = l.FullName,
                EnrolledStudentsCount = c.Enrollments.Count
            }).ToList()
        });

        return new PagedResultDto<LecturerDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<IEnumerable<LecturerDto>> GetAllLecturersAsync()
    {
        var lecturers = await _lecturerRepository.GetAllAsync();
        return lecturers.Select(l => new LecturerDto
        {
            PersonId = l.PersonId,
            FullName = l.FullName,
            Email = l.Email,
            StaffNumber = l.StaffNumber,
            Department = l.Department,
            AssignedCoursesCount = l.Courses.Count
        });
    }

    public async Task<LecturerDto?> GetLecturerByIdAsync(int id)
    {
        var l = await _lecturerRepository.GetByIdAsync(id);
        if (l == null) return null;

        return new LecturerDto
        {
            PersonId = l.PersonId,
            FullName = l.FullName,
            Email = l.Email,
            StaffNumber = l.StaffNumber,
            Department = l.Department,
            AssignedCoursesCount = l.Courses.Count,
            AssignedCourses = l.Courses.Select(c => new CourseDto
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                CourseCode = c.CourseCode,
                LecturerId = c.LecturerId,
                LecturerName = l.FullName,
                EnrolledStudentsCount = c.Enrollments.Count
            }).ToList()
        };
    }

    public async Task<LecturerDto> CreateLecturerAsync(CreateLecturerDto dto)
    {
        var validation = _lecturerValidator.Validate(dto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        // 1. Auto-generate Staff Number (LECxxxx) if not manually supplied
        string staffNumber;
        if (!string.IsNullOrWhiteSpace(dto.StaffNumber))
        {
            staffNumber = dto.StaffNumber.Trim().ToUpperInvariant();
            if (await _lecturerRepository.StaffNumberExistsAsync(staffNumber))
                throw new InvalidOperationException($"Lecturer ID '{staffNumber}' already exists.");
        }
        else
        {
            var maxCode = await _lecturerRepository.GetMaxStaffNumberAsync("LEC");
            var currentSeq = AccountGenerationUtils.ExtractSequenceNumber(maxCode, "LEC");
            var nextSeq = currentSeq + 1;
            staffNumber = AccountGenerationUtils.FormatNextCode("LEC", nextSeq);

            // Double check uniqueness loop (safety)
            while (await _lecturerRepository.StaffNumberExistsAsync(staffNumber))
            {
                nextSeq++;
                staffNumber = AccountGenerationUtils.FormatNextCode("LEC", nextSeq);
            }
        }

        // 2. Auto-generate school email ([first_name][first_letter_of_last_name][code]@btec.edu.vn) if not manually supplied
        string email;
        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            email = dto.Email.Trim().ToLowerInvariant();
            if (await _lecturerRepository.EmailExistsAsync(email))
                throw new InvalidOperationException($"Email '{email}' is already in use.");
        }
        else
        {
            var baseEmail = AccountGenerationUtils.GenerateBtecEmail(dto.FullName, staffNumber);
            email = baseEmail;
            var counter = 1;
            while (await _lecturerRepository.EmailExistsAsync(email) || await _userAccountRepository.UsernameExistsAsync(email))
            {
                var prefix = baseEmail.Substring(0, baseEmail.IndexOf('@'));
                email = $"{prefix}{counter}@btec.edu.vn";
                counter++;
            }
        }

        var lecturer = new Lecturer
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            StaffNumber = staffNumber,
            Department = dto.Department.Trim()
        };

        await _lecturerRepository.AddAsync(lecturer);

        // 3. Automatically provision corresponding UserAccount with Temporary Password = Staff Number
        var temporaryPassword = staffNumber; // e.g. "LEC0001"

        var userAccount = new UserAccount
        {
            PersonId = lecturer.PersonId,
            Username = email, // Email serves as the login username
            Role = "Lecturer",
            IsActive = true
        };
        userAccount.PasswordHash = _passwordHasher.HashPassword(userAccount, temporaryPassword);

        await _userAccountRepository.AddAsync(userAccount);

        return new LecturerDto
        {
            PersonId = lecturer.PersonId,
            FullName = lecturer.FullName,
            Email = lecturer.Email,
            StaffNumber = lecturer.StaffNumber,
            Department = lecturer.Department,
            AssignedCoursesCount = 0,
            HasUserAccount = true,
            Username = userAccount.Username,
            GeneratedPassword = temporaryPassword
        };
    }

    public async Task<LecturerDto> UpdateLecturerAsync(int id, UpdateLecturerDto dto)
    {
        var lecturer = await _lecturerRepository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Lecturer with ID {id} was not found.");

        var createDto = new CreateLecturerDto
        {
            FullName = dto.FullName,
            Email = null,
            StaffNumber = null,
            Department = dto.Department
        };

        var validation = _lecturerValidator.Validate(createDto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        lecturer.FullName = dto.FullName.Trim();
        lecturer.Department = dto.Department.Trim();

        await _lecturerRepository.UpdateAsync(lecturer);

        return new LecturerDto
        {
            PersonId = lecturer.PersonId,
            FullName = lecturer.FullName,
            Email = lecturer.Email,
            StaffNumber = lecturer.StaffNumber,
            Department = lecturer.Department,
            AssignedCoursesCount = lecturer.Courses.Count
        };
    }

    public async Task<bool> DeleteLecturerAsync(int id)
    {
        var lecturer = await _lecturerRepository.GetByIdAsync(id);
        if (lecturer == null) return false;

        await _lecturerRepository.DeleteAsync(lecturer);
        return true;
    }

    public async Task<bool> AssignCoursesToLecturerAsync(int lecturerId, List<int> courseIds)
    {
        var lecturer = await _lecturerRepository.GetByIdAsync(lecturerId)
            ?? throw new KeyNotFoundException($"Lecturer with ID {lecturerId} was not found.");

        var allCourses = await _courseRepository.GetAllAsync();
        foreach (var c in allCourses)
        {
            var trackedCourse = await _courseRepository.GetByIdAsync(c.CourseId);
            if (trackedCourse == null) continue;

            if (courseIds.Contains(trackedCourse.CourseId))
            {
                if (trackedCourse.LecturerId != lecturerId)
                {
                    trackedCourse.LecturerId = lecturerId;
                    await _courseRepository.UpdateAsync(trackedCourse);
                }
            }
            else if (trackedCourse.LecturerId == lecturerId)
            {
                trackedCourse.LecturerId = null;
                await _courseRepository.UpdateAsync(trackedCourse);
            }
        }

        return true;
    }
    #endregion

    #region Enrollments
    public async Task<PagedResultDto<EnrollmentDto>> GetEnrollmentsPagedAsync(
        int? studentId,
        int? courseId,
        int pageNumber,
        int pageSize)
    {
        var (items, totalCount) = await _enrollmentRepository.GetPagedAsync(
            studentId, courseId, pageNumber, pageSize);

        var dtos = items.Select(e =>
        {
            var singleRecord = e.AcademicRecords.FirstOrDefault();
            return new EnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                StudentId = e.StudentId,
                StudentName = e.Student?.FullName ?? string.Empty,
                StudentNumber = e.Student?.StudentNumber ?? string.Empty,
                StudentEmail = e.Student?.Email ?? string.Empty,
                CourseId = e.CourseId,
                CourseName = e.Course?.CourseName ?? string.Empty,
                CourseCode = e.Course?.CourseCode ?? string.Empty,
                Major = e.Course?.Major ?? string.Empty,
                ClassName = e.ClassName,
                Semester = e.Semester,
                EnrollmentDate = e.EnrollmentDate,
                FinalGrade = singleRecord?.Grade,
                Comment = singleRecord?.Comment,
                Status = singleRecord != null
                    ? (singleRecord.Grade.HasValue ? (singleRecord.Grade >= 5.0m ? "Passed" : "Not Passed") : "Studying")
                    : "Studying"
            };
        });

        return new PagedResultDto<EnrollmentDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<EnrollmentDto> AssignStudentToCourseAsync(CreateEnrollmentDto dto)
    {
        var validation = _enrollmentValidator.Validate(dto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        if (!await _studentRepository.ExistsAsync(dto.StudentId))
            throw new KeyNotFoundException($"Student with ID {dto.StudentId} was not found.");

        if (!await _courseRepository.ExistsAsync(dto.CourseId))
            throw new KeyNotFoundException($"Course with ID {dto.CourseId} was not found.");

        if (await _enrollmentRepository.ExistsAsync(dto.StudentId, dto.CourseId))
            throw new InvalidOperationException("This student is already enrolled in this course.");

        var enrollment = new Enrollment
        {
            StudentId = dto.StudentId,
            CourseId = dto.CourseId,
            ClassName = dto.ClassName.Trim(),
            Semester = dto.Semester.Trim(),
            EnrollmentDate = DateTime.UtcNow
        };

        // Initialize single AcademicRecord with "Studying" status
        enrollment.AcademicRecords.Add(new AcademicRecord
        {
            AssessmentName = "Final",
            Grade = null,
            Comment = null,
            Result = "Studying"
        });

        await _enrollmentRepository.AddAsync(enrollment);

        var created = await _enrollmentRepository.GetByIdAsync(enrollment.EnrollmentId);

        return new EnrollmentDto
        {
            EnrollmentId = enrollment.EnrollmentId,
            StudentId = enrollment.StudentId,
            StudentName = created?.Student?.FullName ?? string.Empty,
            StudentNumber = created?.Student?.StudentNumber ?? string.Empty,
            StudentEmail = created?.Student?.Email ?? string.Empty,
            CourseId = enrollment.CourseId,
            CourseName = created?.Course?.CourseName ?? string.Empty,
            CourseCode = created?.Course?.CourseCode ?? string.Empty,
            Major = created?.Course?.Major ?? string.Empty,
            ClassName = enrollment.ClassName,
            Semester = enrollment.Semester,
            EnrollmentDate = enrollment.EnrollmentDate,
            FinalGrade = null,
            Comment = null,
            Status = "Studying"
        };
    }

    public async Task<bool> RemoveStudentFromCourseAsync(int enrollmentId)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
        if (enrollment == null) return false;

        await _enrollmentRepository.DeleteAsync(enrollment);
        return true;
    }
    #endregion

    #region Semesters
    public async Task<IEnumerable<SemesterDto>> GetAllSemestersAsync()
    {
        var semesters = await _semesterRepository.GetAllAsync();
        return semesters.Select(s => new SemesterDto
        {
            SemesterId = s.SemesterId,
            SemesterName = s.SemesterName,
            AcademicYear = s.AcademicYear,
            StartDate = s.StartDate,
            EndDate = s.EndDate,
            TermStatus = GetTermStatus(s)
        });
    }

    public async Task<SemesterDto?> GetSemesterByIdAsync(int id)
    {
        var s = await _semesterRepository.GetByIdAsync(id);
        if (s == null) return null;

        return new SemesterDto
        {
            SemesterId = s.SemesterId,
            SemesterName = s.SemesterName,
            AcademicYear = s.AcademicYear,
            StartDate = s.StartDate,
            EndDate = s.EndDate,
            TermStatus = GetTermStatus(s)
        };
    }

    public async Task<SemesterDto> CreateSemesterAsync(CreateSemesterDto dto)
    {
        var validation = _semesterValidator.Validate(dto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        var semester = new Semester
        {
            SemesterName = dto.SemesterName.Trim(),
            AcademicYear = dto.AcademicYear.Trim(),
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TermStatus = dto.TermStatus
        };

        await _semesterRepository.AddAsync(semester);

        return new SemesterDto
        {
            SemesterId = semester.SemesterId,
            SemesterName = semester.SemesterName,
            AcademicYear = semester.AcademicYear,
            StartDate = semester.StartDate,
            EndDate = semester.EndDate,
            TermStatus = GetTermStatus(semester)
        };
    }

    public async Task<SemesterDto> UpdateSemesterAsync(int id, UpdateSemesterDto dto)
    {
        var semester = await _semesterRepository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Semester with ID {id} was not found.");

        var createDto = new CreateSemesterDto
        {
            SemesterName = dto.SemesterName,
            AcademicYear = dto.AcademicYear,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TermStatus = dto.TermStatus
        };
        var validation = _semesterValidator.Validate(createDto);
        if (!validation.IsValid)
            throw new ArgumentException(string.Join(" ", validation.Errors));

        semester.SemesterName = dto.SemesterName.Trim();
        semester.AcademicYear = dto.AcademicYear.Trim();
        semester.StartDate = dto.StartDate;
        semester.EndDate = dto.EndDate;
        semester.TermStatus = dto.TermStatus;

        await _semesterRepository.UpdateAsync(semester);

        return new SemesterDto
        {
            SemesterId = semester.SemesterId,
            SemesterName = semester.SemesterName,
            AcademicYear = semester.AcademicYear,
            StartDate = semester.StartDate,
            EndDate = semester.EndDate,
            TermStatus = GetTermStatus(semester)
        };
    }

    public async Task<bool> DeleteSemesterAsync(int id)
    {
        var semester = await _semesterRepository.GetByIdAsync(id);
        if (semester == null) return false;

        await _semesterRepository.DeleteAsync(semester);
        return true;
    }
    #endregion

    #region Cohorts & Classes
    public async Task<IEnumerable<CohortDto>> GetAllCohortsAsync()
    {
        var cohorts = await _classRepository.GetAllCohortsAsync();
        return cohorts.Select(c => new CohortDto
        {
            CohortId = c.CohortId,
            CohortCode = c.CohortCode,
            CohortName = c.CohortName
        });
    }

    public async Task<CohortDto> CreateCohortAsync(CreateCohortDto dto)
    {
        var nextCode = !string.IsNullOrWhiteSpace(dto.CohortCode)
            ? dto.CohortCode.Trim()
            : await _classRepository.GetNextCohortCodeAsync();

        var existing = await _classRepository.GetCohortByCodeAsync(nextCode);
        if (existing != null)
            throw new InvalidOperationException($"Cohort '{nextCode}' already exists.");

        var name = !string.IsNullOrWhiteSpace(dto.CohortName)
            ? dto.CohortName.Trim()
            : $"Cohort {nextCode}";

        var cohort = new Cohort
        {
            CohortCode = nextCode,
            CohortName = name,
            CreatedAt = DateTime.UtcNow
        };

        await _classRepository.AddCohortAsync(cohort);

        return new CohortDto
        {
            CohortId = cohort.CohortId,
            CohortCode = cohort.CohortCode,
            CohortName = cohort.CohortName
        };
    }

    public async Task<IEnumerable<ClassDto>> GetAllClassesAsync()
    {
        var classes = await _classRepository.GetAllClassesAsync();
        return classes.Select(c => new ClassDto
        {
            ClassId = c.ClassId,
            ClassCode = c.ClassCode,
            ClassName = c.ClassName,
            Major = c.Major,
            CohortCode = c.CohortCode,
            StudentCount = c.ClassStudents.Count,
            CourseCount = c.ClassCourses.Count,
            SemesterId = c.SemesterId,
            TermName = c.Semester == null ? null : $"{c.Semester.SemesterName} {c.Semester.AcademicYear}"
        });
    }

    public async Task<ClassDto?> GetClassByIdAsync(int classId)
    {
        var c = await _classRepository.GetClassByIdAsync(classId);
        if (c == null) return null;

        return new ClassDto
        {
            ClassId = c.ClassId,
            ClassCode = c.ClassCode,
            ClassName = c.ClassName,
            Major = c.Major,
            CohortCode = c.CohortCode,
            StudentCount = c.ClassStudents.Count,
            CourseCount = c.ClassCourses.Count,
            SemesterId = c.SemesterId,
            TermName = c.Semester == null ? null : $"{c.Semester.SemesterName} {c.Semester.AcademicYear}"
        };
    }

    public async Task<ClassDto> CreateClassAsync(CreateClassDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Major) || !StandardMajors.IsValid(dto.Major))
            throw new ArgumentException("Invalid major.");

        var cohortCode = string.IsNullOrWhiteSpace(dto.CohortCode) ? "01" : dto.CohortCode.Trim();
        var generatedCode = await _classRepository.GenerateNextClassCodeAsync(dto.Major, cohortCode);

        var classEntity = new ClassEntity
        {
            ClassCode = generatedCode,
            ClassName = $"Class {generatedCode}",
            Major = dto.Major.Trim(),
            CohortCode = cohortCode,
            CreatedAt = DateTime.UtcNow
        };

        await _classRepository.AddClassAsync(classEntity);

        return new ClassDto
        {
            ClassId = classEntity.ClassId,
            ClassCode = classEntity.ClassCode,
            ClassName = classEntity.ClassName,
            Major = classEntity.Major,
            CohortCode = classEntity.CohortCode,
            StudentCount = 0,
            CourseCount = 0
        };
    }

    public async Task<bool> DeleteClassAsync(int classId)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId);
        if (cls == null) return false;

        await _classRepository.DeleteClassAsync(classId);
        return true;
    }

    public async Task<IEnumerable<ClassStudentDto>> GetClassStudentsAsync(int classId)
    {
        var students = await _classRepository.GetClassStudentsAsync(classId);
        return students.Select(cs => new ClassStudentDto
        {
            ClassStudentId = cs.ClassStudentId,
            StudentId = cs.StudentId,
            StudentNumber = cs.Student.StudentNumber,
            FullName = cs.Student.FullName,
            Email = cs.Student.Email,
            AcademicProgram = cs.Student.AcademicProgram,
            AssignedDate = cs.AssignedDate
        });
    }

    public async Task<IEnumerable<StudentDto>> GetCandidateStudentsForClassAsync(int classId)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        // 1. Get all students of that class's Major
        var (allMajorStudents, _) = await _studentRepository.GetPagedAsync(
            null, cls.Major, "StudentNumber", false, 1, 1000);

        // 2. Get all student IDs already assigned to any class in this Cohort
        var assignedInCohort = (await _classRepository.GetAssignedStudentIdsInCohortAsync(cls.CohortCode)).ToHashSet();

        // 3. Filter candidate students: belonging to Major AND not yet assigned to any class in this Cohort
        return allMajorStudents
            .Where(s => !assignedInCohort.Contains(s.PersonId))
            .Select(s => new StudentDto
            {
                PersonId = s.PersonId,
                StudentNumber = s.StudentNumber,
                FullName = s.FullName,
                Email = s.Email,
                AcademicProgram = s.AcademicProgram
            })
            .ToList();
    }

    public async Task<bool> AddStudentsToClassAsync(int classId, AddStudentsToClassDto dto)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        if (dto.StudentIds == null || dto.StudentIds.Count == 0) return true;

        await _classRepository.AddStudentsToClassAsync(classId, dto.StudentIds);

        // Auto-enroll all newly added students to all currently assigned ClassCourses
        var classCourses = await _classRepository.GetClassCoursesAsync(classId);
        foreach (var studentId in dto.StudentIds)
        {
            foreach (var cc in classCourses)
            {
                if (!await _enrollmentRepository.ExistsAsync(studentId, cc.CourseId))
                {
                    var enrollment = new Enrollment
                    {
                        StudentId = studentId,
                        CourseId = cc.CourseId,
                        ClassName = cls.ClassCode,
                        Semester = cc.Semester,
                        EnrollmentDate = DateTime.UtcNow
                    };
                    enrollment.AcademicRecords.Add(new AcademicRecord
                    {
                        AssessmentName = "Final",
                        Grade = null,
                        Comment = null,
                        Result = "Studying"
                    });
                    await _enrollmentRepository.AddAsync(enrollment);
                }
            }
        }

        return true;
    }

    public async Task<bool> RemoveStudentFromClassAsync(int classId, int studentId)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        await _classRepository.RemoveStudentFromClassAsync(classId, studentId);

        // Remove enrollments associated with this class
        var enrollments = await _enrollmentRepository.GetByStudentIdAsync(studentId);
        foreach (var en in enrollments.Where(e => e.ClassName == cls.ClassCode))
        {
            await _enrollmentRepository.DeleteAsync(en);
        }

        return true;
    }

    public async Task<bool> TransferStudentClassAsync(int fromClassId, TransferStudentClassDto dto)
    {
        var fromClass = await _classRepository.GetClassByIdAsync(fromClassId)
            ?? throw new KeyNotFoundException($"Source class with ID {fromClassId} was not found.");
        var toClass = await _classRepository.GetClassByIdAsync(dto.TargetClassId)
            ?? throw new KeyNotFoundException($"Target class with ID {dto.TargetClassId} was not found.");

        await _classRepository.TransferStudentAsync(fromClassId, dto.TargetClassId, dto.StudentId);

        // Update ClassName on student enrollments from old class to new class
        var enrollments = await _enrollmentRepository.GetByStudentIdAsync(dto.StudentId);
        foreach (var en in enrollments.Where(e => e.ClassName == fromClass.ClassCode))
        {
            en.ClassName = toClass.ClassCode;
            await _enrollmentRepository.UpdateAsync(en);
        }

        // Auto-enroll to any courses in target class not yet enrolled
        var targetCourses = await _classRepository.GetClassCoursesAsync(dto.TargetClassId);
        foreach (var cc in targetCourses)
        {
            if (!await _enrollmentRepository.ExistsAsync(dto.StudentId, cc.CourseId))
            {
                var enrollment = new Enrollment
                {
                    StudentId = dto.StudentId,
                    CourseId = cc.CourseId,
                    ClassName = toClass.ClassCode,
                    Semester = cc.Semester,
                    EnrollmentDate = DateTime.UtcNow
                };
                enrollment.AcademicRecords.Add(new AcademicRecord
                {
                    AssessmentName = "Final",
                    Grade = null,
                    Comment = null,
                    Result = "Studying"
                });
                await _enrollmentRepository.AddAsync(enrollment);
            }
        }

        return true;
    }

    public async Task<IEnumerable<ClassCourseDto>> GetClassCoursesAsync(int classId)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        var courses = await _classRepository.GetClassCoursesAsync(classId);
        return courses.Select(cc => new ClassCourseDto
        {
            ClassCourseId = cc.ClassCourseId,
            ClassId = cc.ClassId,
            ClassCode = cls.ClassCode,
            CourseId = cc.CourseId,
            CourseCode = cc.Course.CourseCode,
            CourseName = cc.Course.CourseName,
            Semester = cc.Semester,
            SemesterId = cls.SemesterId,
            TermName = cls.Semester == null ? null : $"{cls.Semester.SemesterName} {cls.Semester.AcademicYear}",
            LecturerId = cc.LecturerId,
            LecturerName = cc.Lecturer?.FullName,
            EnrolledStudentsCount = cls.ClassStudents.Count
        });
    }

    public async Task<ClassCourseDto> AssignClassCourseAsync(int classId, AssignClassCourseDto dto)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        var course = await _courseRepository.GetByIdAsync(dto.CourseId)
            ?? throw new KeyNotFoundException($"Course with ID {dto.CourseId} was not found.");

        var existing = await _classRepository.GetClassCourseAsync(classId, dto.CourseId, dto.Semester);
        if (existing != null)
            throw new InvalidOperationException($"Course '{course.CourseName}' is already assigned to this class for semester '{dto.Semester}'.");

        var classCourse = new ClassCourse
        {
            ClassId = classId,
            CourseId = dto.CourseId,
            Semester = dto.Semester.Trim(),
            LecturerId = dto.LecturerId,
            AssignedDate = DateTime.UtcNow
        };

        await _classRepository.AddClassCourseAsync(classCourse);

        // Update Course.LecturerId if assigned
        if (dto.LecturerId.HasValue)
        {
            course.LecturerId = dto.LecturerId.Value;
            await _courseRepository.UpdateAsync(course);
        }

        // Synchronize: Auto-enroll all students in this class into this course & semester
        var classStudents = await _classRepository.GetClassStudentsAsync(classId);
        foreach (var cs in classStudents)
        {
            if (!await _enrollmentRepository.ExistsAsync(cs.StudentId, dto.CourseId))
            {
                var enrollment = new Enrollment
                {
                    StudentId = cs.StudentId,
                    CourseId = dto.CourseId,
                    ClassName = cls.ClassCode,
                    Semester = dto.Semester.Trim(),
                    EnrollmentDate = DateTime.UtcNow
                };
                enrollment.AcademicRecords.Add(new AcademicRecord
                {
                    AssessmentName = "Final",
                    Grade = null,
                    Comment = null,
                    Result = "Studying"
                });
                await _enrollmentRepository.AddAsync(enrollment);
            }
        }

        return new ClassCourseDto
        {
            ClassCourseId = classCourse.ClassCourseId,
            ClassId = classId,
            ClassCode = cls.ClassCode,
            CourseId = course.CourseId,
            CourseCode = course.CourseCode,
            CourseName = course.CourseName,
            Semester = classCourse.Semester,
            LecturerId = classCourse.LecturerId,
            LecturerName = classCourse.Lecturer?.FullName,
            EnrolledStudentsCount = classStudents.Count()
        };
    }

    public async Task<bool> RemoveClassCourseAsync(int classId, int classCourseId)
    {
        var cls = await _classRepository.GetClassByIdAsync(classId)
            ?? throw new KeyNotFoundException($"Class with ID {classId} was not found.");

        var classCourses = await _classRepository.GetClassCoursesAsync(classId);
        var cc = classCourses.FirstOrDefault(c => c.ClassCourseId == classCourseId);
        if (cc == null) return false;

        await _classRepository.RemoveClassCourseAsync(classCourseId);

        // Also remove students enrollments for this class course
        var classStudents = await _classRepository.GetClassStudentsAsync(classId);
        foreach (var cs in classStudents)
        {
            var en = await _enrollmentRepository.GetByStudentAndCourseAsync(cs.StudentId, cc.CourseId);
            if (en != null && en.ClassName == cls.ClassCode)
            {
                await _enrollmentRepository.DeleteAsync(en);
            }
        }

        return true;
    }
    #endregion

    #region Dashboard
    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var (totalStudents, totalLecturers, totalCourses, totalEnrollments) = await _dashboardRepository.GetCountsAsync();
        var rawDistribution = await _dashboardRepository.GetProgramDistributionAsync();

        var programDistribution = rawDistribution.Select(d => new ProgramStudentCountDto
        {
            Program = d.Program,
            Count = d.Count
        });

        return new DashboardStatsDto
        {
            TotalStudents = totalStudents,
            TotalLecturers = totalLecturers,
            TotalCourses = totalCourses,
            TotalEnrollments = totalEnrollments,
            ProgramDistribution = programDistribution
        };
    }
    #endregion

    private static string GetTermStatus(Semester semester)
    {
        if (string.Equals(semester.TermStatus, "Completed", StringComparison.OrdinalIgnoreCase)
            || semester.EndDate.Date < DateTime.Today)
            return "Completed";
        return semester.StartDate.Date > DateTime.Today ? "Upcoming" : "In Progress";
    }
}
