using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTimetableAndAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                migrationBuilder.Sql(
                    """
                    IF OBJECT_ID(N'dbo.Semesters', N'U') IS NOT NULL
                    BEGIN
                        IF COL_LENGTH(N'dbo.Semesters', N'TermStatus') IS NULL
                            ALTER TABLE [dbo].[Semesters] ADD [TermStatus] nvarchar(20) NOT NULL
                                CONSTRAINT [DF_Semesters_TermStatus] DEFAULT N'Upcoming';

                        IF COL_LENGTH(N'dbo.Classes', N'SemesterId') IS NULL
                            ALTER TABLE [dbo].[Classes] ADD [SemesterId] int NULL;
                        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Classes_Semesters_SemesterId')
                            ALTER TABLE [dbo].[Classes] ADD CONSTRAINT [FK_Classes_Semesters_SemesterId]
                                FOREIGN KEY ([SemesterId]) REFERENCES [dbo].[Semesters]([SemesterId]) ON DELETE SET NULL;
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Classes') AND name = N'IX_Classes_SemesterId')
                            CREATE INDEX [IX_Classes_SemesterId] ON [dbo].[Classes]([SemesterId]);

                        IF COL_LENGTH(N'dbo.Courses', N'Major') IS NULL
                            ALTER TABLE [dbo].[Courses] ADD [Major] nvarchar(100) NOT NULL
                                CONSTRAINT [DF_Courses_Major] DEFAULT N'Software Engineering';
                        IF COL_LENGTH(N'dbo.Enrollments', N'ClassName') IS NULL
                            ALTER TABLE [dbo].[Enrollments] ADD [ClassName] nvarchar(50) NOT NULL
                                CONSTRAINT [DF_Enrollments_ClassName] DEFAULT N'SE08201';
                        IF COL_LENGTH(N'dbo.Enrollments', N'Semester') IS NULL
                            ALTER TABLE [dbo].[Enrollments] ADD [Semester] nvarchar(20) NOT NULL
                                CONSTRAINT [DF_Enrollments_Semester] DEFAULT N'Spring';
                        IF COL_LENGTH(N'dbo.AcademicRecords', N'Comment') IS NULL
                            ALTER TABLE [dbo].[AcademicRecords] ADD [Comment] nvarchar(500) NULL;

                        IF OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
                            CREATE TABLE [dbo].[Rooms] (
                                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Rooms] PRIMARY KEY,
                                [RoomName] nvarchar(50) NOT NULL,
                                [Building] nvarchar(50) NOT NULL,
                                [Capacity] int NOT NULL,
                                [IsActive] bit NOT NULL
                            );
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Rooms') AND name = N'IX_Rooms_RoomName')
                            CREATE UNIQUE INDEX [IX_Rooms_RoomName] ON [dbo].[Rooms]([RoomName]);

                        IF OBJECT_ID(N'dbo.ScheduleSessions', N'U') IS NULL
                            CREATE TABLE [dbo].[ScheduleSessions] (
                                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ScheduleSessions] PRIMARY KEY,
                                [ClassId] int NOT NULL,
                                [ClassCourseId] int NOT NULL,
                                [SemesterId] int NOT NULL,
                                [RoomId] int NOT NULL,
                                [SessionDate] date NOT NULL,
                                [Slot] int NOT NULL,
                                CONSTRAINT [FK_ScheduleSessions_Classes_ClassId] FOREIGN KEY ([ClassId]) REFERENCES [dbo].[Classes]([ClassId]) ON DELETE CASCADE,
                                CONSTRAINT [FK_ScheduleSessions_ClassCourses_ClassCourseId] FOREIGN KEY ([ClassCourseId]) REFERENCES [dbo].[ClassCourses]([ClassCourseId]),
                                CONSTRAINT [FK_ScheduleSessions_Semesters_SemesterId] FOREIGN KEY ([SemesterId]) REFERENCES [dbo].[Semesters]([SemesterId]),
                                CONSTRAINT [FK_ScheduleSessions_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [dbo].[Rooms]([Id])
                            );
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ScheduleSessions') AND name = N'IX_ScheduleSessions_ClassId_SessionDate_Slot')
                            CREATE UNIQUE INDEX [IX_ScheduleSessions_ClassId_SessionDate_Slot] ON [dbo].[ScheduleSessions]([ClassId], [SessionDate], [Slot]);
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ScheduleSessions') AND name = N'IX_ScheduleSessions_RoomId_SessionDate_Slot')
                            CREATE UNIQUE INDEX [IX_ScheduleSessions_RoomId_SessionDate_Slot] ON [dbo].[ScheduleSessions]([RoomId], [SessionDate], [Slot]);
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ScheduleSessions') AND name = N'IX_ScheduleSessions_ClassCourseId')
                            CREATE INDEX [IX_ScheduleSessions_ClassCourseId] ON [dbo].[ScheduleSessions]([ClassCourseId]);
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ScheduleSessions') AND name = N'IX_ScheduleSessions_SemesterId')
                            CREATE INDEX [IX_ScheduleSessions_SemesterId] ON [dbo].[ScheduleSessions]([SemesterId]);

                        IF OBJECT_ID(N'dbo.AttendanceRecords', N'U') IS NULL
                            CREATE TABLE [dbo].[AttendanceRecords] (
                                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY,
                                [ScheduleSessionId] int NOT NULL,
                                [StudentId] int NOT NULL,
                                [Attended] bit NULL,
                                [AbsenceReason] nvarchar(1000) NULL,
                                CONSTRAINT [FK_AttendanceRecords_ScheduleSessions_ScheduleSessionId] FOREIGN KEY ([ScheduleSessionId]) REFERENCES [dbo].[ScheduleSessions]([Id]) ON DELETE CASCADE,
                                CONSTRAINT [FK_AttendanceRecords_People_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [dbo].[People]([PersonId]) ON DELETE CASCADE
                            );
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AttendanceRecords') AND name = N'IX_AttendanceRecords_ScheduleSessionId_StudentId')
                            CREATE UNIQUE INDEX [IX_AttendanceRecords_ScheduleSessionId_StudentId] ON [dbo].[AttendanceRecords]([ScheduleSessionId], [StudentId]);
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AttendanceRecords') AND name = N'IX_AttendanceRecords_StudentId')
                            CREATE INDEX [IX_AttendanceRecords_StudentId] ON [dbo].[AttendanceRecords]([StudentId]);

                        IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Enrollments') AND name = N'IX_Enrollments_StudentId_CourseId')
                            DROP INDEX [IX_Enrollments_StudentId_CourseId] ON [dbo].[Enrollments];
                        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Enrollments') AND name = N'IX_Enrollments_StudentId_CourseId_Semester')
                            CREATE UNIQUE INDEX [IX_Enrollments_StudentId_CourseId_Semester]
                                ON [dbo].[Enrollments]([StudentId], [CourseId], [Semester]);
                    END;
                    """);
                return;
            }

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_Courses_CourseId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StudentId_CourseId",
                table: "Enrollments");

            migrationBuilder.AddColumn<string>(
                name: "ClassName",
                table: "Enrollments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "SE08201");

            migrationBuilder.AddColumn<string>(
                name: "Semester",
                table: "Enrollments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Spring");

            migrationBuilder.AddColumn<string>(
                name: "Major",
                table: "Courses",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Software Engineering");

            migrationBuilder.AlterColumn<string>(
                name: "Result",
                table: "AcademicRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Studying",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<decimal>(
                name: "Grade",
                table: "AcademicRecords",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "AssessmentName",
                table: "AcademicRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Final",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "Comment",
                table: "AcademicRecords",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Cohorts",
                columns: table => new
                {
                    CohortId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CohortCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CohortName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cohorts", x => x.CohortId);
                });

            migrationBuilder.CreateTable(
                name: "Rooms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Building = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Semesters",
                columns: table => new
                {
                    SemesterId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SemesterName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AcademicYear = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TermStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Upcoming")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Semesters", x => x.SemesterId);
                });

            migrationBuilder.CreateTable(
                name: "Classes",
                columns: table => new
                {
                    ClassId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Major = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CohortCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Classes", x => x.ClassId);
                    table.ForeignKey(
                        name: "FK_Classes_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ClassCourses",
                columns: table => new
                {
                    ClassCourseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Semester = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LecturerId = table.Column<int>(type: "int", nullable: true),
                    AssignedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassCourses", x => x.ClassCourseId);
                    table.ForeignKey(
                        name: "FK_ClassCourses_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassCourses_People_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ClassStudents",
                columns: table => new
                {
                    ClassStudentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AssignedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassStudents", x => x.ClassStudentId);
                    table.ForeignKey(
                        name: "FK_ClassStudents_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassStudents_People_StudentId",
                        column: x => x.StudentId,
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    ClassCourseId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    SessionDate = table.Column<DateTime>(type: "date", nullable: false),
                    Slot = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleSessions_ClassCourses_ClassCourseId",
                        column: x => x.ClassCourseId,
                        principalTable: "ClassCourses",
                        principalColumn: "ClassCourseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduleSessions_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScheduleSessions_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduleSessions_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ScheduleSessionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Attended = table.Column<bool>(type: "bit", nullable: true),
                    AbsenceReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_People_StudentId",
                        column: x => x.StudentId,
                        principalTable: "People",
                        principalColumn: "PersonId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_ScheduleSessions_ScheduleSessionId",
                        column: x => x.ScheduleSessionId,
                        principalTable: "ScheduleSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_CourseId_Semester",
                table: "Enrollments",
                columns: new[] { "StudentId", "CourseId", "Semester" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_ScheduleSessionId_StudentId",
                table: "AttendanceRecords",
                columns: new[] { "ScheduleSessionId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_StudentId",
                table: "AttendanceRecords",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassCourses_ClassId_CourseId_Semester",
                table: "ClassCourses",
                columns: new[] { "ClassId", "CourseId", "Semester" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassCourses_CourseId",
                table: "ClassCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassCourses_LecturerId",
                table: "ClassCourses",
                column: "LecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_ClassCode",
                table: "Classes",
                column: "ClassCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classes_SemesterId",
                table: "Classes",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassStudents_ClassId_StudentId",
                table: "ClassStudents",
                columns: new[] { "ClassId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassStudents_StudentId",
                table: "ClassStudents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Cohorts_CohortCode",
                table: "Cohorts",
                column: "CohortCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_RoomName",
                table: "Rooms",
                column: "RoomName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSessions_ClassCourseId",
                table: "ScheduleSessions",
                column: "ClassCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSessions_ClassId_SessionDate_Slot",
                table: "ScheduleSessions",
                columns: new[] { "ClassId", "SessionDate", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSessions_RoomId_SessionDate_Slot",
                table: "ScheduleSessions",
                columns: new[] { "RoomId", "SessionDate", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSessions_SemesterId",
                table: "ScheduleSessions",
                column: "SemesterId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Courses_CourseId",
                table: "Enrollments",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "CourseId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_Courses_CourseId",
                table: "Enrollments");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "ClassStudents");

            migrationBuilder.DropTable(
                name: "Cohorts");

            migrationBuilder.DropTable(
                name: "ScheduleSessions");

            migrationBuilder.DropTable(
                name: "ClassCourses");

            migrationBuilder.DropTable(
                name: "Rooms");

            migrationBuilder.DropTable(
                name: "Classes");

            migrationBuilder.DropTable(
                name: "Semesters");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StudentId_CourseId_Semester",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "ClassName",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "Semester",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "Major",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "Comment",
                table: "AcademicRecords");

            migrationBuilder.AlterColumn<string>(
                name: "Result",
                table: "AcademicRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldDefaultValue: "Studying");

            migrationBuilder.AlterColumn<decimal>(
                name: "Grade",
                table: "AcademicRecords",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AssessmentName",
                table: "AcademicRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldDefaultValue: "Final");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_CourseId",
                table: "Enrollments",
                columns: new[] { "StudentId", "CourseId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Courses_CourseId",
                table: "Enrollments",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "CourseId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
