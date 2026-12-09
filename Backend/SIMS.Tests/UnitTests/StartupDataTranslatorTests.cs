using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Infrastructure.Data;

namespace SIMS.Tests.UnitTests;

public class StartupDataTranslatorTests
{
    [Fact]
    public async Task TranslateLegacyValuesAsync_TranslatesKnownVietnameseValuesIdempotently()
    {
        var options = new DbContextOptionsBuilder<SIMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new SIMSDbContext(options);
        var student = new Student
        {
            FullName = "Nguyen Thi Mai",
            Email = "student@university.edu",
            StudentNumber = "SV2026001",
            AcademicProgram = "Kỹ thuật phần mềm"
        };
        var course = new Course
        {
            CourseName = "Lập trình hướng đối tượng",
            CourseCode = "OOP101",
            Major = "Công nghệ bán dẫn"
        };
        var enrollment = new Enrollment
        {
            Student = student,
            Course = course,
            ClassName = "SE0101"
        };
        var academicRecord = new AcademicRecord
        {
            Enrollment = enrollment,
            Result = "Đạt"
        };
        var admin = new Admin
        {
            FullName = "Quản trị viên Hệ thống",
            Email = "admin@university.edu",
            StaffNumber = "ADM001"
        };
        var lecturer = new Lecturer
        {
            FullName = "Tran Van B",
            Email = "lecturer@university.edu",
            StaffNumber = "LEC001",
            Department = "Khoa Công nghệ thông tin"
        };
        var cohort = new Cohort { CohortCode = "01", CohortName = "Khóa 01" };
        var classEntity = new ClassEntity
        {
            ClassCode = "SE0101",
            ClassName = "Lớp SE0101",
            Major = "Kỹ thuật phần mềm",
            CohortCode = "01"
        };

        dbContext.AddRange(student, course, enrollment, academicRecord, admin, lecturer, cohort, classEntity);
        await dbContext.SaveChangesAsync();

        await StartupDataTranslator.TranslateLegacyValuesAsync(dbContext);
        await StartupDataTranslator.TranslateLegacyValuesAsync(dbContext);

        Assert.Equal("System Administrator", admin.FullName);
        Assert.Equal("Department of Information Technology", lecturer.Department);
        Assert.Equal("Software Engineering", student.AcademicProgram);
        Assert.Equal("Object-Oriented Programming", course.CourseName);
        Assert.Equal("Semiconductor Technology", course.Major);
        Assert.Equal("Passed", academicRecord.Result);
        Assert.Equal("Class SE0101", classEntity.ClassName);
        Assert.Equal("Software Engineering", classEntity.Major);
        Assert.Equal("Cohort 01", cohort.CohortName);
    }
}
