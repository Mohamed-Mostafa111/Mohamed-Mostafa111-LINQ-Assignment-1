using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LmsLinq.Types
{
	internal record StudentsAtRisk(string Code, string FullName, DateTime LastLogin);
	internal record MOduleLessonsDetails(string CourseCode, string ModuleTitle, string LessonTitle, short? Minutes);
	internal record SectionWithinZeroStudents(string SectionCode, string CourseTitle, int SectionCapacity);
	internal record HiredInstructorProfile(string HireDate, string FullName, string AcademicTitle);
	internal record StudentSecotionDetails(
		char DayCode,
		string SectionTimeSlots,
		string CourseCode, 
		string CourseName,
		string Location
	);
	internal record InstructorSectionDetails(string SectionCode, string EnrollmentCount, string WaitlistCount);
	internal record FinanceDetails(string PaymentMethod, decimal TotalPayment, decimal MaximumCollectedPayment);
	internal record InstructorNotAssignedSectoin(string DepartmentCode, string FullName, string JobTitle);
	internal record CourseData(string CourseCode , string CourseTitle);
	internal record StudentEnrollmentNames(string FirstName, string LastName);
}
