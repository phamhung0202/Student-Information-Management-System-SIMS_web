using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;

namespace SIMS.Infrastructure.Data;

public static class StartupDataTranslator
{
    private const string LegacyAdminName = "Quản trị viên Hệ thống";
    private const string LegacyDepartment = "Khoa Công nghệ thông tin";
    private const string LegacyCourseName = "Lập trình hướng đối tượng";
    private const string LegacyClassPrefix = "Lớp ";
    private const string LegacyCohortPrefix = "Khóa ";

    private static readonly IReadOnlyDictionary<string, string> MajorTranslations =
        new Dictionary<string, string>
        {
            ["Kỹ thuật phần mềm"] = "Software Engineering",
            ["Công nghệ bán dẫn"] = "Semiconductor Technology",
            ["Quản trị kinh doanh"] = "Business Administration",
            ["Thiết kế đồ họa"] = "Graphic Design"
        };
    private static readonly string[] LegacyMajorNames = MajorTranslations.Keys.ToArray();

    public static async Task TranslateLegacyValuesAsync(
        SIMSDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
        {
            await TranslateSqlServerValuesAsync(dbContext, cancellationToken);
            return;
        }

        var admins = await dbContext.Admins
            .Where(admin => admin.FullName == LegacyAdminName)
            .ToListAsync(cancellationToken);
        foreach (var admin in admins)
        {
            admin.FullName = "System Administrator";
        }

        var lecturers = await dbContext.Lecturers
            .Where(lecturer => lecturer.Department == LegacyDepartment
                || LegacyMajorNames.Contains(lecturer.Department))
            .ToListAsync(cancellationToken);
        foreach (var lecturer in lecturers)
        {
            lecturer.Department = lecturer.Department == LegacyDepartment
                ? "Department of Information Technology"
                : TranslateMajor(lecturer.Department);
        }

        var students = await dbContext.Students
            .Where(student => LegacyMajorNames.Contains(student.AcademicProgram))
            .ToListAsync(cancellationToken);
        foreach (var student in students)
        {
            student.AcademicProgram = TranslateMajor(student.AcademicProgram);
        }

        var courses = await dbContext.Courses
            .Where(course => course.CourseName == LegacyCourseName
                || LegacyMajorNames.Contains(course.Major))
            .ToListAsync(cancellationToken);
        foreach (var course in courses)
        {
            if (course.CourseName == LegacyCourseName)
            {
                course.CourseName = "Object-Oriented Programming";
            }

            course.Major = TranslateMajor(course.Major);
        }

        var classes = await dbContext.Classes
            .Where(classEntity => classEntity.ClassName.StartsWith(LegacyClassPrefix)
                || LegacyMajorNames.Contains(classEntity.Major))
            .ToListAsync(cancellationToken);
        foreach (var classEntity in classes)
        {
            if (classEntity.ClassName.StartsWith(LegacyClassPrefix, StringComparison.Ordinal))
            {
                classEntity.ClassName = $"Class {classEntity.ClassName[LegacyClassPrefix.Length..]}";
            }

            classEntity.Major = TranslateMajor(classEntity.Major);
        }

        var cohorts = await dbContext.Cohorts
            .Where(cohort => cohort.CohortName.StartsWith(LegacyCohortPrefix))
            .ToListAsync(cancellationToken);
        foreach (var cohort in cohorts)
        {
            cohort.CohortName = $"Cohort {cohort.CohortName[LegacyCohortPrefix.Length..]}";
        }

        var records = await dbContext.AcademicRecords
            .Where(record => record.Result == "Đạt" || record.Result == "Không đạt")
            .ToListAsync(cancellationToken);
        foreach (var record in records)
        {
            record.Result = record.Result == "Đạt" ? "Passed" : "Not Passed";
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Task<int> TranslateSqlServerValuesAsync(
        SIMSDbContext dbContext,
        CancellationToken cancellationToken)
    {
        const string sql = """
            IF OBJECT_ID(N'dbo.People', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.People', N'FullName') IS NOT NULL
                    EXEC(N'UPDATE dbo.People SET FullName = N''System Administrator'' WHERE FullName = N''Quản trị viên Hệ thống''');

                IF COL_LENGTH(N'dbo.People', N'Department') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE dbo.People SET Department = N''Department of Information Technology'' WHERE Department = N''Khoa Công nghệ thông tin''');
                    EXEC(N'UPDATE dbo.People SET Department = N''Software Engineering'' WHERE Department = N''Kỹ thuật phần mềm''');
                    EXEC(N'UPDATE dbo.People SET Department = N''Semiconductor Technology'' WHERE Department = N''Công nghệ bán dẫn''');
                    EXEC(N'UPDATE dbo.People SET Department = N''Business Administration'' WHERE Department = N''Quản trị kinh doanh''');
                    EXEC(N'UPDATE dbo.People SET Department = N''Graphic Design'' WHERE Department = N''Thiết kế đồ họa''');
                END

                IF COL_LENGTH(N'dbo.People', N'AcademicProgram') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE dbo.People SET AcademicProgram = N''Software Engineering'' WHERE AcademicProgram = N''Kỹ thuật phần mềm''');
                    EXEC(N'UPDATE dbo.People SET AcademicProgram = N''Semiconductor Technology'' WHERE AcademicProgram = N''Công nghệ bán dẫn''');
                    EXEC(N'UPDATE dbo.People SET AcademicProgram = N''Business Administration'' WHERE AcademicProgram = N''Quản trị kinh doanh''');
                    EXEC(N'UPDATE dbo.People SET AcademicProgram = N''Graphic Design'' WHERE AcademicProgram = N''Thiết kế đồ họa''');
                END
            END;

            IF OBJECT_ID(N'dbo.Courses', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.Courses', N'CourseName') IS NOT NULL
                    EXEC(N'UPDATE dbo.Courses SET CourseName = N''Object-Oriented Programming'' WHERE CourseName = N''Lập trình hướng đối tượng''');

                IF COL_LENGTH(N'dbo.Courses', N'Major') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE dbo.Courses SET Major = N''Software Engineering'' WHERE Major = N''Kỹ thuật phần mềm''');
                    EXEC(N'UPDATE dbo.Courses SET Major = N''Semiconductor Technology'' WHERE Major = N''Công nghệ bán dẫn''');
                    EXEC(N'UPDATE dbo.Courses SET Major = N''Business Administration'' WHERE Major = N''Quản trị kinh doanh''');
                    EXEC(N'UPDATE dbo.Courses SET Major = N''Graphic Design'' WHERE Major = N''Thiết kế đồ họa''');
                END
            END;

            IF OBJECT_ID(N'dbo.Classes', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.Classes', N'ClassName') IS NOT NULL
                    EXEC(N'UPDATE dbo.Classes SET ClassName = N''Class '' + SUBSTRING(ClassName, 5, 8000) WHERE LEFT(ClassName, 4) = N''Lớp ''');

                IF COL_LENGTH(N'dbo.Classes', N'Major') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE dbo.Classes SET Major = N''Software Engineering'' WHERE Major = N''Kỹ thuật phần mềm''');
                    EXEC(N'UPDATE dbo.Classes SET Major = N''Semiconductor Technology'' WHERE Major = N''Công nghệ bán dẫn''');
                    EXEC(N'UPDATE dbo.Classes SET Major = N''Business Administration'' WHERE Major = N''Quản trị kinh doanh''');
                    EXEC(N'UPDATE dbo.Classes SET Major = N''Graphic Design'' WHERE Major = N''Thiết kế đồ họa''');
                END
            END;

            IF OBJECT_ID(N'dbo.Cohorts', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Cohorts', N'CohortName') IS NOT NULL
                EXEC(N'UPDATE dbo.Cohorts SET CohortName = N''Cohort '' + SUBSTRING(CohortName, 6, 8000) WHERE LEFT(CohortName, 5) = N''Khóa ''');

            IF OBJECT_ID(N'dbo.AcademicRecords', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AcademicRecords', N'Result') IS NOT NULL
            BEGIN
                EXEC(N'UPDATE dbo.AcademicRecords SET Result = N''Passed'' WHERE Result = N''Đạt''');
                EXEC(N'UPDATE dbo.AcademicRecords SET Result = N''Not Passed'' WHERE Result = N''Không đạt''');
            END;
            """;

        return dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    private static string TranslateMajor(string major) =>
        MajorTranslations.TryGetValue(major, out var translation) ? translation : major;
}
