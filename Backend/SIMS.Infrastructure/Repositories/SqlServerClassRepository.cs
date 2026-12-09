using Microsoft.EntityFrameworkCore;
using SIMS.Core.Constants;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerClassRepository : IClassRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerClassRepository(SIMSDbContext context)
    {
        _context = context;
    }

    #region Cohorts
    public async Task<IEnumerable<Cohort>> GetAllCohortsAsync()
    {
        return await _context.Cohorts
            .AsNoTracking()
            .OrderBy(c => c.CohortCode)
            .ToListAsync();
    }

    public async Task<Cohort?> GetCohortByCodeAsync(string cohortCode)
    {
        return await _context.Cohorts
            .FirstOrDefaultAsync(c => c.CohortCode == cohortCode);
    }

    public async Task AddCohortAsync(Cohort cohort)
    {
        await _context.Cohorts.AddAsync(cohort);
        await _context.SaveChangesAsync();
    }

    public async Task<string> GetNextCohortCodeAsync()
    {
        var cohorts = await _context.Cohorts.AsNoTracking().ToListAsync();
        int maxSeq = 0;
        foreach (var c in cohorts)
        {
            if (int.TryParse(c.CohortCode, out var val) && val > maxSeq)
            {
                maxSeq = val;
            }
        }
        return (maxSeq + 1).ToString("D2");
    }
    #endregion

    #region Classes
    public async Task<IEnumerable<ClassEntity>> GetAllClassesAsync()
    {
        return await _context.Classes
            .AsNoTracking()
            .Include(c => c.ClassStudents)
            .Include(c => c.ClassCourses)
            .Include(c => c.Semester)
            .OrderBy(c => c.ClassCode)
            .ToListAsync();
    }

    public async Task<ClassEntity?> GetClassByIdAsync(int classId)
    {
        return await _context.Classes
            .Include(c => c.ClassStudents)
                .ThenInclude(cs => cs.Student)
            .Include(c => c.ClassCourses)
                .ThenInclude(cc => cc.Course)
            .Include(c => c.ClassCourses)
                .ThenInclude(cc => cc.Lecturer)
            .Include(c => c.Semester)
            .FirstOrDefaultAsync(c => c.ClassId == classId);
    }

    public async Task<ClassEntity?> GetClassByCodeAsync(string classCode)
    {
        return await _context.Classes
            .Include(c => c.ClassStudents)
            .Include(c => c.ClassCourses)
            .Include(c => c.Semester)
            .FirstOrDefaultAsync(c => c.ClassCode == classCode);
    }

    public async Task<IEnumerable<ClassEntity>> GetClassesByMajorAsync(string major)
    {
        return await _context.Classes
            .AsNoTracking()
            .Where(c => c.Major == major)
            .Include(c => c.ClassStudents)
            .Include(c => c.ClassCourses)
            .OrderBy(c => c.ClassCode)
            .ToListAsync();
    }

    public async Task AddClassAsync(ClassEntity classEntity)
    {
        await _context.Classes.AddAsync(classEntity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteClassAsync(int classId)
    {
        var classEntity = await _context.Classes
            .Include(c => c.ClassStudents)
            .Include(c => c.ClassCourses)
            .FirstOrDefaultAsync(c => c.ClassId == classId);

        if (classEntity != null)
        {
            if (classEntity.ClassStudents.Any())
            {
                _context.ClassStudents.RemoveRange(classEntity.ClassStudents);
            }
            if (classEntity.ClassCourses.Any())
            {
                _context.ClassCourses.RemoveRange(classEntity.ClassCourses);
            }
            _context.Classes.Remove(classEntity);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<string> GenerateNextClassCodeAsync(string major, string cohortCode)
    {
        var prefix = StandardMajors.GetPrefix(major);
        var basePrefix = $"{prefix}{cohortCode}"; // e.g. "SE01"

        var existingCodes = await _context.Classes
            .AsNoTracking()
            .Where(c => c.ClassCode.StartsWith(basePrefix))
            .Select(c => c.ClassCode)
            .ToListAsync();

        int maxSeq = 0;
        foreach (var code in existingCodes)
        {
            var seqPart = code.Substring(basePrefix.Length);
            if (int.TryParse(seqPart, out var num) && num > maxSeq)
            {
                maxSeq = num;
            }
        }

        var nextSeq = (maxSeq + 1).ToString("D2");
        return $"{basePrefix}{nextSeq}";
    }
    #endregion

    #region Students
    public async Task<IEnumerable<ClassStudent>> GetClassStudentsAsync(int classId)
    {
        return await _context.ClassStudents
            .AsNoTracking()
            .Where(cs => cs.ClassId == classId)
            .Include(cs => cs.Student)
            .OrderBy(cs => cs.Student.StudentNumber)
            .ToListAsync();
    }

    public async Task<IEnumerable<int>> GetAssignedStudentIdsInCohortAsync(string cohortCode)
    {
        return await _context.ClassStudents
            .AsNoTracking()
            .Where(cs => cs.Class.CohortCode == cohortCode)
            .Select(cs => cs.StudentId)
            .Distinct()
            .ToListAsync();
    }

    public async Task AddStudentsToClassAsync(int classId, List<int> studentIds)
    {
        var cls = await _context.Classes.FindAsync(classId);
        if (cls == null) return;

        foreach (var sid in studentIds)
        {
            var exists = await _context.ClassStudents.AnyAsync(cs => cs.ClassId == classId && cs.StudentId == sid);
            if (!exists)
            {
                await _context.ClassStudents.AddAsync(new ClassStudent
                {
                    ClassId = classId,
                    StudentId = sid,
                    AssignedDate = DateTime.UtcNow
                });
            }
        }
        await _context.SaveChangesAsync();
    }

    public async Task RemoveStudentFromClassAsync(int classId, int studentId)
    {
        var record = await _context.ClassStudents
            .FirstOrDefaultAsync(cs => cs.ClassId == classId && cs.StudentId == studentId);
        if (record != null)
        {
            _context.ClassStudents.Remove(record);
            await _context.SaveChangesAsync();
        }
    }

    public async Task TransferStudentAsync(int fromClassId, int toClassId, int studentId)
    {
        var fromRecord = await _context.ClassStudents
            .FirstOrDefaultAsync(cs => cs.ClassId == fromClassId && cs.StudentId == studentId);
        if (fromRecord != null)
        {
            _context.ClassStudents.Remove(fromRecord);
        }

        var toExists = await _context.ClassStudents
            .AnyAsync(cs => cs.ClassId == toClassId && cs.StudentId == studentId);
        if (!toExists)
        {
            await _context.ClassStudents.AddAsync(new ClassStudent
            {
                ClassId = toClassId,
                StudentId = studentId,
                AssignedDate = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
    }
    #endregion

    #region ClassCourses
    public async Task<IEnumerable<ClassCourse>> GetClassCoursesAsync(int classId)
    {
        return await _context.ClassCourses
            .AsNoTracking()
            .Where(cc => cc.ClassId == classId)
            .Include(cc => cc.Course)
            .Include(cc => cc.Lecturer)
            .OrderBy(cc => cc.Course.CourseCode)
            .ToListAsync();
    }

    public async Task<ClassCourse?> GetClassCourseAsync(int classId, int courseId, string semester)
    {
        return await _context.ClassCourses
            .Include(cc => cc.Class)
            .Include(cc => cc.Course)
            .Include(cc => cc.Lecturer)
            .FirstOrDefaultAsync(cc => cc.ClassId == classId && cc.CourseId == courseId && cc.Semester == semester);
    }

    public async Task<IEnumerable<ClassCourse>> GetClassCoursesByLecturerAsync(int lecturerPersonId)
    {
        return await _context.ClassCourses
            .AsNoTracking()
            .Where(cc => cc.LecturerId == lecturerPersonId)
            .Include(cc => cc.Class)
                .ThenInclude(c => c.ClassStudents)
            .Include(cc => cc.Class)
                .ThenInclude(c => c.Semester)
            .Include(cc => cc.Course)
            .OrderBy(cc => cc.Class.ClassCode)
            .ThenBy(cc => cc.Course.CourseCode)
            .ToListAsync();
    }

    public async Task AddClassCourseAsync(ClassCourse classCourse)
    {
        await _context.ClassCourses.AddAsync(classCourse);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveClassCourseAsync(int classCourseId)
    {
        var cc = await _context.ClassCourses.FindAsync(classCourseId);
        if (cc != null)
        {
            _context.ClassCourses.Remove(cc);
            await _context.SaveChangesAsync();
        }
    }
    #endregion
}
