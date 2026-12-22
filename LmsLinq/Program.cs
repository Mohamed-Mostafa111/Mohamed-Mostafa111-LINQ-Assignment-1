using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using LmsLinq.Types;
using System.Reflection;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments

var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();

//LinqOperatorSmoke.Run(db);

//Q1
#region Q1 STUDENT SUCCESS OFFICER
var RiskedStudents = db.StudentList
	.Where(S => S.AdmissionDate.Year == 2025)
	.Join(
		   db.UserList,
		   S => S.UserId,
		   U => U.Id,
		   (S, U) => new StudentsAtRisk(
			Code: S.StudentNumber,
			FullName: $"{U.FirstName} {U.LastName}",
			LastLogin: U.LastLoginAtUtc ?? DateTime.MinValue
		   )
	)
	.Where(
			 U => U.LastLogin == null ||
			 (DateTime.UtcNow - U.LastLogin).Days >= 30
	)
	.OrderBy(U => U.LastLogin)
	.ThenBy(S => S.Code)
	.ToList();

var RiskedStudentsQuery =
	(from S in db.StudentList
	 where S.AdmissionDate.Year == 2025
	 join U in db.UserList on S.UserId equals U.Id
	 let lastLogin = U.LastLoginAtUtc ?? DateTime.MinValue
	 where lastLogin == null || (DateTime.UtcNow - lastLogin).Days >= 30
	 orderby lastLogin, S.StudentNumber
	 select new StudentsAtRisk(
		 Code: S.StudentNumber,
		 FullName: $"{U.FirstName} {U.LastName}",
		 LastLogin: lastLogin
	 )).ToList();

foreach (var S in RiskedStudents)
{
	var LastLogin = S.LastLogin == DateTime.MinValue ? "Never" : S.LastLogin.ToString("yyyy-MM-dd");

	Console.WriteLine($"{S.Code} {S.FullName} {LastLogin}");
}
#endregion
/*------------------------------------------------------------------------------------------------------------------*/
////Q2
#region Q2 COURSE DESIGNER
var FirstMOdule = db.CourseList
	.Where(Course => Course.Code == "CS101")
	.Join
	(
	  db.CourseModuleList,
	  Course => Course.Id,
	  Module => Module.CourseId,
	  (Course, Module) => (Course, Module)
	)
	.OrderBy(Module => Module.Module.SortOrder)
	.FirstOrDefault();

var ModuleLessonsDetails = db.CourseModuleList
	.Where(Module => Module.Title == FirstMOdule.Module.Title)
	.Join
	(
	  db.LessonList,
	  CourseModule => CourseModule.Id,
	  Lesson => Lesson.ModuleId,
	  (CourseModule, Lesson) =>
	  new MOduleLessonsDetails(
		CourseCode: CourseModule.Course.Code,
		ModuleTitle: CourseModule.Title,
		LessonTitle: Lesson.Title,
		Minutes: Lesson.EstimatedMinutes
	  )
	)
	.OrderBy(Lesson => Lesson.LessonTitle)
	.ToList();


// Query Syntax
var firstModuleQuery =
	(from course in db.CourseList
	 where course.Code == "CS101"
	 join module in db.CourseModuleList on course.Id equals module.CourseId
	 orderby module.SortOrder
	 select new { Course = course, Module = module })
	.FirstOrDefault();

var moduleLessonsDetailsQuery =
	(from module in db.CourseModuleList
	 where module.Title == firstModuleQuery.Module.Title
	 join lesson in db.LessonList on module.Id equals lesson.ModuleId
	 orderby lesson.Title
	 select new MOduleLessonsDetails(
		 CourseCode: module.Course.Code,
		 ModuleTitle: module.Title,
		 LessonTitle: lesson.Title,
		 Minutes: lesson.EstimatedMinutes
	 )).ToList();

int index = 1;
var totalMinutes = ModuleLessonsDetails.Sum(Lesson => Lesson.Minutes ?? 0);



foreach (var Module in ModuleLessonsDetails)
{
	Console.WriteLine($"{index++} {Module.CourseCode} {Module.ModuleTitle} {Module.LessonTitle} {Module.Minutes} Minutes");
}
Console.WriteLine($"Module Total Minutes: {totalMinutes} Minutes");
#endregion
/*------------------------------------------------------------------------------------------------------------------*/

//Q3
#region 03 REGISTRAR
var SectionsWithZeroStudents = db.CourseList
	.Join(
		db.SectionList,
		Course => Course.Id,
		Section => Section.CourseId,
		(Course, Section) => new { Course, Section }
	)
	.Join(
		db.AcademicTermList,
		CourseSection => CourseSection.Section.TermId,
		AcademicTerm => AcademicTerm.Id,
		(CourseSection, AcademicTerm) => new { CourseSection, AcademicTerm }
	)
	.LeftJoin(
		db.EnrollmentList,
		CourseSectionTerm => CourseSectionTerm.CourseSection.Section.Id,
		Enrollment => Enrollment.SectionId,
		(CourseSectionTerm, Enrollments) => new { CourseSectionTerm, Enrollments }
	)
	.Where(CourseSectionTerm => CourseSectionTerm.Enrollments == null && CourseSectionTerm.CourseSectionTerm.AcademicTerm.TermCode == "2026-SPRING")
	.Select(SectionWithinZeroStudents => new SectionWithinZeroStudents
	(
		SectionCode: SectionWithinZeroStudents.CourseSectionTerm.CourseSection.Section.SectionCode,
		CourseTitle: SectionWithinZeroStudents.CourseSectionTerm.CourseSection.Course.Title,
		SectionCapacity: SectionWithinZeroStudents.CourseSectionTerm.CourseSection.Section.Capacity
	)).ToList();
foreach (var Section in SectionsWithZeroStudents)
{
	Console.WriteLine($"{Section.SectionCode} {Section.CourseTitle} {Section.SectionCapacity}");
}
#endregion

/*------------------------------------------------------------------------------------------------------------------*/

//Q4 

#region 04  HR MANAGER
var InstructorProfiles = db.UserList
	.Join(
		db.InstructorList,
		User => User.Id,
		Instructor => Instructor.UserId,
		(User, Instructor) => new { User, Instructor }
	)
	.Join(

		db.DepartmentList.Where(Department => Department.Code == "SE"),
		InstructorProfile => InstructorProfile.Instructor.DepartmentId,
		Department => Department.Id,
		(InstructorProfile, Department) => new HiredInstructorProfile(
		   FullName: $"{InstructorProfile.User.FirstName} {InstructorProfile.User.LastName}",
		   HireDate: InstructorProfile.Instructor.HireDate.ToString("yyyy-MM-dd"),
		   AcademicTitle: InstructorProfile.Instructor.AcademicTitle
		)
	)
	.OrderBy(InstructorProfile => InstructorProfile.HireDate)
	.Take(5)
	.ToList();

foreach (var Instructor in InstructorProfiles)
{
	Console.WriteLine($"{Instructor.HireDate} {Instructor.FullName} {Instructor.AcademicTitle}");
}
#endregion

/*------------------------------------------------------------------------------------------------------------------*/

//Q5
#region 05 STUDENT APP
var RankedDayes = new Dictionary<char, int>
{
	['S'] = 1,
	['M'] = 2,
	['T'] = 3,
	['W'] = 4,
	['R'] = 5,
	['F'] = 6
};

var StudentSectionDetails = db.StudentList
	.Where(StudentProfile => StudentProfile.StudentNumber == "S202500108")
	.Join(
	   db.EnrollmentList,
	   StudentProfile => StudentProfile.Id,
	   Enrollment => Enrollment.StudentId,
	   (StudentProfile, Enrollment) => new { StudentProfile, Enrollment }
	)
	.Join(
	  db.EnrollmentStatusList.Where(EnrollmentStatus => EnrollmentStatus.Name == "Enrolled"),
	  StudentProfileEnrollment => StudentProfileEnrollment.Enrollment.EnrollmentStatusId,
	  EnrollmentStatus => EnrollmentStatus.Id,
	  (StudentProfileEnrollment, EnrollmentStatus) => new { StudentProfileEnrollment, EnrollmentStatus }
	)
	.Join(
	  db.SectionList,
	  StudentProfileEnrollmentStatus => StudentProfileEnrollmentStatus.StudentProfileEnrollment.Enrollment.SectionId,
	  Section => Section.Id,
	  (StudentProfileEnrollmentStatus, Section) => new { StudentProfileEnrollmentStatus, Section }
	)
	.Join(
	  db.AcademicTermList.Where(Term => Term.TermCode == "2026-SPRING"),
	  StudentProfileEnrollmentStatusSection => StudentProfileEnrollmentStatusSection.Section.TermId,
	  AcademicTerm => AcademicTerm.Id,
	  (StudentProfileEnrollmentStatusSection, AcademicTerm) => new { StudentProfileEnrollmentStatusSection, AcademicTerm }
	)
	.Join(
	  db.CourseList,
	  StudentProfileEnrollmentStatusSectionAcademicTerm =>
												  StudentProfileEnrollmentStatusSectionAcademicTerm
												  .StudentProfileEnrollmentStatusSection
												  .Section
												  .CourseId,
	  Course => Course.Id,
	  (StudentProfileEnrollmentStatusSectionAcademicTerm, Course) => new { StudentProfileEnrollmentStatusSectionAcademicTerm, Course }
	)
	.Join(
	  db.SectionMeetingSlotList,
	  StudentProfileEnrollmentStatusSectionAcademicTermMeetingSlot =>
												  StudentProfileEnrollmentStatusSectionAcademicTermMeetingSlot
												  .StudentProfileEnrollmentStatusSectionAcademicTerm.
												  StudentProfileEnrollmentStatusSection.
												  Section.
												  Id,
	  SectionMeetingSlot => SectionMeetingSlot.SectionId,
	  (StudentProfileEnrollmentStatusSectionAcademicTermMeetingSlot, SectionMeetingSlot) =>
											new StudentSecotionDetails(
												DayCode: SectionMeetingSlot.DayCode,
												SectionTimeSlots: $"{SectionMeetingSlot.StartTime.ToString(":HH")}" +
																	   $"-{SectionMeetingSlot.EndTime.ToString("HH:mm")}",
												CourseCode: StudentProfileEnrollmentStatusSectionAcademicTermMeetingSlot.Course.Code,

												CourseName: StudentProfileEnrollmentStatusSectionAcademicTermMeetingSlot
															.Course
															.Title,
												Location: SectionMeetingSlot.Section.Location
											)

	)
	.OrderBy(MeetingSlots => RankedDayes.GetValueOrDefault(MeetingSlots.DayCode, 999))
	.ThenBy(StudentSecotionDetails => StudentSecotionDetails.SectionTimeSlots)
	.ToList();

foreach (var Section in StudentSectionDetails)
{
	Console.WriteLine($"{Section.DayCode} {Section.SectionTimeSlots} {Section.CourseCode} {Section.CourseName} @{Section.Location}");
}
#endregion
/*------------------------------------------------------------------------------------------------------------------*/

//Q6

#region INSTRUCTOR DASHBOARD
var SectionsInstructorReport = db.InstructorList
	.Where(Instructor => Instructor.EmployeeNumber == "EMP-2015-1000")
	.Join(
		db.SectionInstructorList,
		Instructor => Instructor.Id,
		SectionInstructor => SectionInstructor.InstructorId,
		(Instructor, SectionInstructor) => new { Instructor, SectionInstructor.SectionId }
	)
	.Join(db.SectionList,
		InstructorSection => InstructorSection.SectionId,
		Section => Section.Id,
		(InstructorSection, Section) => new { Section }
	)
	.Join(
		db.AcademicTermList.Where(Term => Term.TermCode == "2026-SPRING"),
		InstructorSections => InstructorSections.Section.TermId,
		AcademicTerm => AcademicTerm.Id,
		(SectionsAcademicTerm, AcademicTerm) => new { SectionsAcademicTerm }
	)
	.LeftJoin(
		db.EnrollmentList.Join(
		db.EnrollmentStatusList.Where(EnrollmentStatus => EnrollmentStatus.Name == "Enrolled" || EnrollmentStatus.Name == "Waitlisted"),
		InstructorSectionsAcademicTermEnrollment => InstructorSectionsAcademicTermEnrollment.EnrollmentStatusId,
		EnrollmentStatus => EnrollmentStatus.Id,
		(InstructorSectionsAcademicTermEnrollment, EnrollmentStatus) => new { InstructorSectionsAcademicTermEnrollment, EnrollmentStatus }
	),
		InstructorSectionsAcademicTerm => InstructorSectionsAcademicTerm.SectionsAcademicTerm.Section.Id,
		Enrollment => Enrollment.InstructorSectionsAcademicTermEnrollment.SectionId,
		(InstructorSectionsAcademicTerm, Enrollment) => new { InstructorSectionsAcademicTerm, Enrollment }
	)
	.GroupBy(Section => new
	{
		SectionCode = Section.InstructorSectionsAcademicTerm.SectionsAcademicTerm.Section.SectionCode
						   ,
		Capacity = Section.InstructorSectionsAcademicTerm.SectionsAcademicTerm.Section.Capacity
	}

	)
	.Select(SectionGroup => new InstructorSectionDetails(
		SectionCode: SectionGroup.Key.SectionCode,
		EnrollmentCount: $"({(SectionGroup.Key.Capacity == 0 ?
														   0 :
		(int)Math.Round((double)SectionGroup.Count(Section => Section.Enrollment != null && Section.Enrollment.EnrollmentStatus.Name == "Enrolled") / SectionGroup.Key.Capacity * 100.0))}%)",
		WaitlistCount: SectionGroup.Count(Section => Section.Enrollment != null && Section.Enrollment.EnrollmentStatus.Name == "Waitlisted").ToString()
	))
	.OrderBy(Section => Section.SectionCode)
	.ToList();

foreach (var Section in SectionsInstructorReport)
{
	Console.WriteLine($"{Section.SectionCode} {Section.EnrollmentCount} {Section.WaitlistCount}");
}
#endregion
/*------------------------------------------------------------------------------------------------------------------*/

//Q7 

#region 7 CFO
var FinanceReport = db.PaymentList
	.RightJoin(
		 db.PaymentMethodList,
		 Payment => Payment.PaymentMethodId,
		 PaymentMethod => PaymentMethod.Id,
		 (Payment, PaymentMethod) => new { Payment, PaymentMethod }
	)
	.GroupBy(PaymentMethod => PaymentMethod.PaymentMethod.Name)
	.Select(PaymentMethod => new FinanceDetails(
		PaymentMethod: PaymentMethod.Key,
		TotalPayment: PaymentMethod.Sum(Payment => Payment.Payment?.Amount ?? 0),
		MaximumCollectedPayment: PaymentMethod.Max(Payment => Payment.Payment?.Amount ?? 0)
	))
	.OrderByDescending(PaymentMethod => PaymentMethod.TotalPayment)
	.ToList();

foreach (var PaymentMethod in FinanceReport)
{
	Console.WriteLine($"{PaymentMethod.PaymentMethod} {PaymentMethod.TotalPayment:C} {PaymentMethod.MaximumCollectedPayment:C}");
}
#endregion
/*------------------------------------------------------------------------------------------------------------------*/

//Q8 
#region 08 DEPARTMENT SCHEDULER

var InstructorNotAssignedSections = db.UserList
	.Join(
		db.InstructorList.Join(
			db.DepartmentList,
			Instructor => Instructor.DepartmentId,
			Department => Department.Id,
			(Instructor, Department) => new { Instructor, Department }
		),
		User => User.Id,
		InstructorDepartment => InstructorDepartment.Instructor.UserId,
		(User, InstructorDepartment) => new { User.FirstName, User.LastName, InstructorDepartment.Department.Code, InstructorDepartment.Instructor.Id, InstructorDepartment.Instructor.AcademicTitle }
	)
	.LeftJoin(

	   db.SectionInstructorList.Join(
		   db.SectionList,
		   InstructorSection => InstructorSection.SectionId,
			Section => Section.Id,
			(InstructorSection, Section) => new { InstructorSection, Section }
	   )
	   .Join(
			db.AcademicTermList.Where(Term => Term.AcademicYear == 2026),
			Section => Section.Section.TermId,
			Term => Term.Id,
			(InstructorSectionTerm, Term) => new { InstructorSectionTerm, Term }
	   ),

	   Instructor => Instructor.Id,
	   SectionInstructor => SectionInstructor.InstructorSectionTerm.InstructorSection.InstructorId,
	   (Instructor, Section) => new { Instructor, Section }
	)

	.Where(instructor => instructor.Section == null)
	.Select(InstructorSectionTerm => new InstructorNotAssignedSectoin(
		DepartmentCode: InstructorSectionTerm.Instructor.Code,
		FullName: $"{InstructorSectionTerm.Instructor.FirstName} {InstructorSectionTerm.Instructor.LastName}",
		JobTitle: InstructorSectionTerm.Instructor.AcademicTitle
	)).ToList();

foreach (var item in InstructorNotAssignedSections)
{
	Console.WriteLine($"{item.DepartmentCode} {item.FullName} {item.JobTitle}");
}

#endregion
/*------------------------------------------------------------------------------------------------------------------*/

//Q9
#region SEARCH PAGE
var CourseDataReport = db.CourseList
	.Where(Course => Course.Title.Contains("data", StringComparison.OrdinalIgnoreCase))
	.Select(Course => new CourseData(
	  CourseCode: Course.Code,
	  CourseTitle: Course.Title
	)).ToList();
Console.WriteLine($"{CourseDataReport.Count} Results; Courses Tab:");
foreach (var Course in CourseDataReport)
{
	Console.WriteLine($"{Course.CourseCode} {Course.CourseTitle}");
}
#endregion

/*------------------------------------------------------------------------------------------------------------------*/
//Q11
#region 11 CLASS ROSTER

var StudentEnrollmentNamesReport = db.SectionList
	.Where(Section => Section.SectionCode == "CS101-T6-S1")
	.Join(
		db.EnrollmentList.
		Join(
			  db.EnrollmentStatusList.Where(EnrollmentStatus => EnrollmentStatus.Name == "Enrolled"),
			  Enrollment => Enrollment.EnrollmentStatusId,
			  EnrollmentStatus => EnrollmentStatus.Id,
			  (Enrollment, EnrollmentStatus) => new { Enrollment, EnrollmentStatus }
		),
		Section => Section.Id,
		Enrollment => Enrollment.Enrollment.SectionId,
		(Section, Enrollment) => new { Section, Enrollment }
	)
	.Join(
		db.StudentList,
		SectionEnrollment => SectionEnrollment.Enrollment.Enrollment.StudentId,
		Student => Student.Id,
		(SectionEnrollment, Student) => new { SectionEnrollment, Student }
	)
	.Join(
		db.UserList,
		SectionEnrollmentStudent => SectionEnrollmentStudent.Student.UserId,
		User => User.Id,
		(SectionEnrollmentStudent, User) => new StudentEnrollmentNames(
			FirstName: User.FirstName,
			LastName: User.LastName
		)
	)
    .OrderBy(Student => Student.LastName)
	.ThenBy(Student => Student.FirstName)
	.Skip(10)
	.Take(10)
	.ToList();

Console.WriteLine(string.Join(" | ", StudentEnrollmentNamesReport.Select(Student => $"{Student.LastName}, {Student.FirstName}")));

#endregion
/*------------------------------------------------------------------------------------------------------------------*/