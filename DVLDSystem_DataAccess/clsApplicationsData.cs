using System;
using System.Data;
using static DVLDSystem_DataAccess.clsDBExecutor;

namespace DVLDSystem_DataAccess
{
    public static class clsApplicationData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM Applications_View ORDER BY ApplicationID DESC");

        public static DataRow GetByID(int applicationID) =>
            ExecuteRow("SELECT * FROM Applications WHERE ApplicationID = @ID", P("@ID", applicationID));

        public static int AddNew(int personID, DateTime date, int typeID, byte status, DateTime lastStatusDate, decimal paidFees, int userID) =>
            Insert(@"INSERT INTO Applications (ApplicantPersonID, ApplicationDate, ApplicationTypeID, ApplicationStatus, LastStatusDate, PaidFees, CreatedByUserID)
                     VALUES (@Person, @Date, @Type, @Status, @LastDate, @Fees, @User)",
                P("@Person", personID), P("@Date", date), P("@Type", typeID), P("@Status", status),
                P("@LastDate", lastStatusDate), P("@Fees", paidFees), P("@User", userID));

        public static bool Update(int applicationID, int personID, DateTime date, int typeID, byte status, DateTime lastStatusDate, decimal paidFees, int userID) =>
            ExecuteNonQuery(@"UPDATE Applications SET ApplicantPersonID = @Person, ApplicationDate = @Date, ApplicationTypeID = @Type,
                                     ApplicationStatus = @Status, LastStatusDate = @LastDate, PaidFees = @Fees, CreatedByUserID = @User
                              WHERE ApplicationID = @ID",
                P("@ID", applicationID), P("@Person", personID), P("@Date", date), P("@Type", typeID), P("@Status", status),
                P("@LastDate", lastStatusDate), P("@Fees", paidFees), P("@User", userID)) > 0;

        public static bool UpdateStatus(int applicationID, byte status) =>
            ExecuteNonQuery("UPDATE Applications SET ApplicationStatus = @Status, LastStatusDate = GETDATE() WHERE ApplicationID = @ID",
                P("@ID", applicationID), P("@Status", status)) > 0;

        public static bool Delete(int applicationID) =>
            ExecuteNonQuery("DELETE FROM Applications WHERE ApplicationID = @ID", P("@ID", applicationID)) > 0;

        /// <summary>Returns the ID of an unfinished (New) application of this type for this person, or -1.
        /// For local license applications pass the license class to restrict the check to that class.</summary>
        public static int GetActiveApplicationID(int personID, int typeID, int licenseClassID = -1)
        {
            object id = ExecuteScalar(@"SELECT TOP 1 a.ApplicationID FROM Applications a
                                        LEFT JOIN LocalDrivingLicenseApplications l ON l.ApplicationID = a.ApplicationID
                                        WHERE a.ApplicantPersonID = @Person AND a.ApplicationTypeID = @Type AND a.ApplicationStatus = 1
                                          AND (@Class = -1 OR l.LicenseClassID = @Class)",
                P("@Person", personID), P("@Type", typeID), P("@Class", licenseClassID));
            return id == null ? -1 : Convert.ToInt32(id);
        }
    }

    public static class clsLocalDrivingLicenseApplicationData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM LocalDrivingLicenseApplications_View ORDER BY LDLAppID DESC");

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM LocalDrivingLicenseApplications WHERE LocalDrivingLicenseApplicationID = @ID", P("@ID", id));

        public static DataRow GetByApplicationID(int applicationID) =>
            ExecuteRow("SELECT * FROM LocalDrivingLicenseApplications WHERE ApplicationID = @ID", P("@ID", applicationID));

        public static int AddNew(int applicationID, int licenseClassID) =>
            Insert("INSERT INTO LocalDrivingLicenseApplications (ApplicationID, LicenseClassID) VALUES (@App, @Class)",
                P("@App", applicationID), P("@Class", licenseClassID));

        public static bool Update(int id, int applicationID, int licenseClassID) =>
            ExecuteNonQuery("UPDATE LocalDrivingLicenseApplications SET ApplicationID = @App, LicenseClassID = @Class WHERE LocalDrivingLicenseApplicationID = @ID",
                P("@ID", id), P("@App", applicationID), P("@Class", licenseClassID)) > 0;

        public static bool Delete(int id) =>
            ExecuteNonQuery("DELETE FROM LocalDrivingLicenseApplications WHERE LocalDrivingLicenseApplicationID = @ID", P("@ID", id)) > 0;

        public static bool HasPassedTest(int id, int testTypeID) =>
            Exists(@"SELECT 1 FROM TestAppointments ta JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
                     WHERE ta.LocalDrivingLicenseApplicationID = @ID AND ta.TestTypeID = @Type AND t.TestResult = 1",
                P("@ID", id), P("@Type", testTypeID));

        public static bool HasAttendedTest(int id, int testTypeID) =>
            Exists(@"SELECT 1 FROM TestAppointments ta JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
                     WHERE ta.LocalDrivingLicenseApplicationID = @ID AND ta.TestTypeID = @Type",
                P("@ID", id), P("@Type", testTypeID));

        public static int GetTrialsCount(int id, int testTypeID) =>
            Convert.ToInt32(ExecuteScalar(@"SELECT COUNT(*) FROM TestAppointments ta JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
                                            WHERE ta.LocalDrivingLicenseApplicationID = @ID AND ta.TestTypeID = @Type",
                P("@ID", id), P("@Type", testTypeID)));

        public static bool HasActiveAppointment(int id, int testTypeID) =>
            Exists("SELECT 1 FROM TestAppointments WHERE LocalDrivingLicenseApplicationID = @ID AND TestTypeID = @Type AND IsLocked = 0",
                P("@ID", id), P("@Type", testTypeID));

        public static int GetPassedTestsCount(int id) =>
            Convert.ToInt32(ExecuteScalar(@"SELECT COUNT(DISTINCT ta.TestTypeID) FROM TestAppointments ta
                                            JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
                                            WHERE ta.LocalDrivingLicenseApplicationID = @ID AND t.TestResult = 1", P("@ID", id)));

        public static bool HasAnyAppointment(int id) =>
            Exists("SELECT 1 FROM TestAppointments WHERE LocalDrivingLicenseApplicationID = @ID", P("@ID", id));
    }

    public static class clsTestAppointmentData
    {
        public static DataTable GetForApplication(int ldlAppID, int testTypeID) =>
            ExecuteQuery(@"SELECT ta.TestAppointmentID AS AppointmentID, ta.AppointmentDate, ta.PaidFees, ta.IsLocked,
                                  CASE WHEN t.TestID IS NULL THEN '' WHEN t.TestResult = 1 THEN 'Pass' ELSE 'Fail' END AS Result
                           FROM TestAppointments ta LEFT JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
                           WHERE ta.LocalDrivingLicenseApplicationID = @ID AND ta.TestTypeID = @Type
                           ORDER BY ta.TestAppointmentID DESC",
                P("@ID", ldlAppID), P("@Type", testTypeID));

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM TestAppointments WHERE TestAppointmentID = @ID", P("@ID", id));

        public static int AddNew(int testTypeID, int ldlAppID, DateTime date, decimal fees, int userID, int? retakeAppID) =>
            Insert(@"INSERT INTO TestAppointments (TestTypeID, LocalDrivingLicenseApplicationID, AppointmentDate, PaidFees, CreatedByUserID, IsLocked, RetakeTestApplicationID)
                     VALUES (@Type, @App, @Date, @Fees, @User, 0, @Retake)",
                P("@Type", testTypeID), P("@App", ldlAppID), P("@Date", date), P("@Fees", fees), P("@User", userID), P("@Retake", retakeAppID));

        public static bool UpdateDate(int id, DateTime date) =>
            ExecuteNonQuery("UPDATE TestAppointments SET AppointmentDate = @Date WHERE TestAppointmentID = @ID AND IsLocked = 0",
                P("@ID", id), P("@Date", date)) > 0;

        public static bool Lock(int id) =>
            ExecuteNonQuery("UPDATE TestAppointments SET IsLocked = 1 WHERE TestAppointmentID = @ID", P("@ID", id)) > 0;
    }

    public static class clsTestData
    {
        public static DataRow GetByID(int testID) =>
            ExecuteRow(@"SELECT t.*, ta.TestTypeID, ta.LocalDrivingLicenseApplicationID FROM Tests t
                         JOIN TestAppointments ta ON ta.TestAppointmentID = t.TestAppointmentID WHERE t.TestID = @ID", P("@ID", testID));

        public static DataRow GetByAppointmentID(int appointmentID) =>
            ExecuteRow("SELECT * FROM Tests WHERE TestAppointmentID = @ID", P("@ID", appointmentID));

        /// <summary>The most recent test taken for this application and test type.</summary>
        public static DataRow GetLastTest(int ldlAppID, int testTypeID) =>
            ExecuteRow(@"SELECT TOP 1 t.* FROM Tests t JOIN TestAppointments ta ON ta.TestAppointmentID = t.TestAppointmentID
                         WHERE ta.LocalDrivingLicenseApplicationID = @ID AND ta.TestTypeID = @Type ORDER BY t.TestID DESC",
                P("@ID", ldlAppID), P("@Type", testTypeID));

        public static int AddNew(int appointmentID, bool result, byte? score, string notes, int userID) =>
            Insert("INSERT INTO Tests (TestAppointmentID, TestResult, Score, Notes, CreatedByUserID) VALUES (@App, @Result, @Score, @Notes, @User)",
                P("@App", appointmentID), P("@Result", result), P("@Score", score), P("@Notes", notes), P("@User", userID));
    }
}
