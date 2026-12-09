using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;

namespace SIMS.Infrastructure.Data;

public class SIMSDbContext : DbContext
{
    public SIMSDbContext(DbContextOptions<SIMSDbContext> options) : base(options)
    {
    }

    public DbSet<Person> People => Set<Person>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<Cohort> Cohorts => Set<Cohort>();
    public DbSet<ClassEntity> Classes => Set<ClassEntity>();
    public DbSet<ClassStudent> ClassStudents => Set<ClassStudent>();
    public DbSet<ClassCourse> ClassCourses => Set<ClassCourse>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<AcademicRecord> AcademicRecords => Set<AcademicRecord>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<ScheduleSession> ScheduleSessions => Set<ScheduleSession>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Table-per-Hierarchy (TPH) Inheritance Configuration for Person
        modelBuilder.Entity<Person>(entity =>
        {
            entity.ToTable("People");
            entity.HasKey(p => p.PersonId);
            entity.Property(p => p.FullName).IsRequired().HasMaxLength(150);
            entity.Property(p => p.Email).IsRequired().HasMaxLength(150);
            entity.HasIndex(p => p.Email).IsUnique();

            // Setup TPH Discriminator
            entity.HasDiscriminator<string>("PersonType")
                  .HasValue<Student>("Student")
                  .HasValue<Lecturer>("Lecturer")
                  .HasValue<Admin>("Admin");
        });

        // 2. Student Subtype Configuration
        modelBuilder.Entity<Student>(entity =>
        {
            entity.Property(s => s.StudentNumber).HasMaxLength(50);
            entity.Property(s => s.AcademicProgram).HasMaxLength(100);
            entity.HasIndex(s => s.StudentNumber).IsUnique().HasFilter("[StudentNumber] IS NOT NULL");
        });

        // 3. Lecturer Subtype Configuration
        modelBuilder.Entity<Lecturer>(entity =>
        {
            entity.Property(l => l.StaffNumber).HasMaxLength(50);
            entity.Property(l => l.Department).HasMaxLength(100);
        });

        // 4. Admin Subtype Configuration
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.Property(a => a.StaffNumber).HasMaxLength(50);
        });

        // 5. Course Configuration
        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses");
            entity.HasKey(c => c.CourseId);
            entity.Property(c => c.CourseName).IsRequired().HasMaxLength(200);
            entity.Property(c => c.CourseCode).IsRequired().HasMaxLength(50);
            entity.Property(c => c.Major).IsRequired().HasMaxLength(100).HasDefaultValue("Software Engineering");
            entity.HasIndex(c => c.CourseCode).IsUnique();

            // Course -> Lecturer (Many to Zero-or-One)
            entity.HasOne(c => c.Lecturer)
                  .WithMany(l => l.Courses)
                  .HasForeignKey(c => c.LecturerId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // 5b. Semester Configuration
        modelBuilder.Entity<Semester>(entity =>
        {
            entity.ToTable("Semesters");
            entity.HasKey(s => s.SemesterId);
            entity.Property(s => s.SemesterName).IsRequired().HasMaxLength(50);
            entity.Property(s => s.AcademicYear).IsRequired().HasMaxLength(50);
            entity.Property(s => s.TermStatus).IsRequired().HasMaxLength(20).HasDefaultValue("Upcoming");
        });

        // 5c. Cohort & Class Management Configurations
        modelBuilder.Entity<Cohort>(entity =>
        {
            entity.ToTable("Cohorts");
            entity.HasKey(c => c.CohortId);
            entity.Property(c => c.CohortCode).IsRequired().HasMaxLength(10);
            entity.Property(c => c.CohortName).IsRequired().HasMaxLength(50);
            entity.HasIndex(c => c.CohortCode).IsUnique();
        });

        modelBuilder.Entity<ClassEntity>(entity =>
        {
            entity.ToTable("Classes");
            entity.HasKey(c => c.ClassId);
            entity.Property(c => c.ClassCode).IsRequired().HasMaxLength(20);
            entity.Property(c => c.ClassName).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Major).IsRequired().HasMaxLength(100);
            entity.Property(c => c.CohortCode).IsRequired().HasMaxLength(10);
            entity.HasIndex(c => c.ClassCode).IsUnique();
            entity.HasOne(c => c.Semester)
                .WithMany()
                .HasForeignKey(c => c.SemesterId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.ToTable("Rooms");
            entity.HasKey(room => room.Id);
            entity.Property(room => room.RoomName).IsRequired().HasMaxLength(50);
            entity.Property(room => room.Building).IsRequired().HasMaxLength(50);
            entity.HasIndex(room => room.RoomName).IsUnique();
            entity.HasData(
                new Room { Id = 1, RoomName = "London 01", Building = "London", Capacity = 30, IsActive = true },
                new Room { Id = 2, RoomName = "London 02", Building = "London", Capacity = 30, IsActive = true },
                new Room { Id = 3, RoomName = "London 03", Building = "London", Capacity = 30, IsActive = true },
                new Room { Id = 4, RoomName = "London 04", Building = "London", Capacity = 30, IsActive = true },
                new Room { Id = 5, RoomName = "London 05", Building = "London", Capacity = 30, IsActive = true },
                new Room { Id = 6, RoomName = "Manchester 01", Building = "Manchester", Capacity = 30, IsActive = true },
                new Room { Id = 7, RoomName = "Manchester 02", Building = "Manchester", Capacity = 30, IsActive = true },
                new Room { Id = 8, RoomName = "Manchester 03", Building = "Manchester", Capacity = 30, IsActive = true },
                new Room { Id = 9, RoomName = "Manchester 04", Building = "Manchester", Capacity = 30, IsActive = true },
                new Room { Id = 10, RoomName = "Manchester 05", Building = "Manchester", Capacity = 30, IsActive = true });
        });

        modelBuilder.Entity<ScheduleSession>(entity =>
        {
            entity.ToTable("ScheduleSessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.SessionDate).HasColumnType("date");
            entity.HasIndex(session => new { session.RoomId, session.SessionDate, session.Slot }).IsUnique();
            entity.HasIndex(session => new { session.ClassId, session.SessionDate, session.Slot }).IsUnique();
            entity.HasOne(session => session.Class).WithMany(cls => cls.ScheduleSessions)
                .HasForeignKey(session => session.ClassId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(session => session.ClassCourse).WithMany()
                .HasForeignKey(session => session.ClassCourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(session => session.Semester).WithMany()
                .HasForeignKey(session => session.SemesterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(session => session.Room).WithMany(room => room.Sessions)
                .HasForeignKey(session => session.RoomId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable("AttendanceRecords");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.AbsenceReason).HasMaxLength(1000);
            entity.HasIndex(record => new { record.ScheduleSessionId, record.StudentId }).IsUnique();
            entity.HasOne(record => record.ScheduleSession).WithMany(session => session.AttendanceRecords)
                .HasForeignKey(record => record.ScheduleSessionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(record => record.Student).WithMany()
                .HasForeignKey(record => record.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClassStudent>(entity =>
        {
            entity.ToTable("ClassStudents");
            entity.HasKey(cs => cs.ClassStudentId);
            entity.HasOne(cs => cs.Class)
                  .WithMany(c => c.ClassStudents)
                  .HasForeignKey(cs => cs.ClassId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(cs => cs.Student)
                  .WithMany()
                  .HasForeignKey(cs => cs.StudentId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(cs => new { cs.ClassId, cs.StudentId }).IsUnique();
        });

        modelBuilder.Entity<ClassCourse>(entity =>
        {
            entity.ToTable("ClassCourses");
            entity.HasKey(cc => cc.ClassCourseId);
            entity.Property(cc => cc.Semester).IsRequired().HasMaxLength(50);
            entity.HasOne(cc => cc.Class)
                  .WithMany(c => c.ClassCourses)
                  .HasForeignKey(cc => cc.ClassId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(cc => cc.Course)
                  .WithMany()
                  .HasForeignKey(cc => cc.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(cc => cc.Lecturer)
                  .WithMany()
                  .HasForeignKey(cc => cc.LecturerId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(cc => new { cc.ClassId, cc.CourseId, cc.Semester }).IsUnique();
        });

        // 6. Enrollment Configuration
        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("Enrollments");
            entity.HasKey(e => e.EnrollmentId);
            entity.Property(e => e.ClassName).IsRequired().HasMaxLength(50).HasDefaultValue("SE08201");
            entity.Property(e => e.Semester).IsRequired().HasMaxLength(20).HasDefaultValue("Spring");

            // Enrollment -> Student (Many to One)
            entity.HasOne(e => e.Student)
                  .WithMany(s => s.Enrollments)
                  .HasForeignKey(e => e.StudentId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Enrollment -> Course (Many to One)
            entity.HasOne(e => e.Course)
                  .WithMany(c => c.Enrollments)
                  .HasForeignKey(e => e.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Composite Unique Constraint: A student cannot enroll in the same course twice in the same semester
            entity.HasIndex(e => new { e.StudentId, e.CourseId, e.Semester }).IsUnique();
        });

        // 7. AcademicRecord Configuration
        modelBuilder.Entity<AcademicRecord>(entity =>
        {
            entity.ToTable("AcademicRecords");
            entity.HasKey(r => r.RecordId);
            entity.Property(r => r.AssessmentName).IsRequired().HasMaxLength(100).HasDefaultValue("Final");
            entity.Property(r => r.Grade).HasPrecision(5, 2);
            entity.Property(r => r.Comment).HasMaxLength(500);
            entity.Property(r => r.Result).IsRequired().HasMaxLength(50).HasDefaultValue("Studying");

            // AcademicRecord -> Enrollment (Many to One)
            entity.HasOne(r => r.Enrollment)
                  .WithMany(e => e.AcademicRecords)
                  .HasForeignKey(r => r.EnrollmentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 8. UserAccount Configuration
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("UserAccounts");
            entity.HasKey(u => u.UserId);
            entity.Property(u => u.Username).IsRequired().HasMaxLength(100);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).IsRequired().HasMaxLength(50);
            entity.HasIndex(u => u.Username).IsUnique();

            // UserAccount -> Person (One-to-One or Zero-to-One)
            entity.HasOne(u => u.Person)
                  .WithOne(p => p.UserAccount)
                  .HasForeignKey<UserAccount>(u => u.PersonId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
