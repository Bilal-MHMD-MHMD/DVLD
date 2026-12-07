using System;
using System.Data;
using static DVLDSystem_DataAccess.clsDBExecutor;

namespace DVLDSystem_DataAccess
{
    public static class clsDriverData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM Drivers_View ORDER BY DriverID DESC");

        public static DataRow GetByID(int driverID) =>
            ExecuteRow("SELECT * FROM Drivers WHERE DriverID = @ID", P("@ID", driverID));

        public static DataRow GetByPersonID(int personID) =>
            ExecuteRow("SELECT * FROM Drivers WHERE PersonID = @ID", P("@ID", personID));

        public static int AddNew(int personID, int userID) =>
            Insert("INSERT INTO Drivers (PersonID, CreatedByUserID, CreatedDate) VALUES (@Person, @User, GETDATE())",
                P("@Person", personID), P("@User", userID));
    }

    public static class clsLicenseData
    {
        public static DataRow GetByID(int licenseID) =>
            ExecuteRow("SELECT * FROM Licenses WHERE LicenseID = @ID", P("@ID", licenseID));

        public static DataRow GetByApplicationID(int applicationID) =>
            ExecuteRow("SELECT * FROM Licenses WHERE ApplicationID = @ID", P("@ID", applicationID));

        public static DataTable GetDriverLicenses(int driverID) =>
            ExecuteQuery(@"SELECT l.LicenseID AS LicID, l.ApplicationID AS AppID, lc.ClassName, l.IssueDate, l.ExpirationDate,
                                  l.IsActive,
                                  CASE l.IssueReason WHEN 1 THEN 'First Time' WHEN 2 THEN 'Renew'
                                       WHEN 3 THEN 'Replacement (Damaged)' ELSE 'Replacement (Lost)' END AS IssueReason
                           FROM Licenses l JOIN LicenseClasses lc ON lc.LicenseClassID = l.LicenseClass
                           WHERE l.DriverID = @ID ORDER BY l.IsActive DESC, l.ExpirationDate DESC", P("@ID", driverID));

        /// <summary>True when the person already holds (or held) a license of this class.</summary>
        public static bool PersonHasLicenseOfClass(int personID, int licenseClassID) =>
            Exists(@"SELECT 1 FROM Licenses l JOIN Drivers d ON d.DriverID = l.DriverID
                     WHERE d.PersonID = @Person AND l.LicenseClass = @Class",
                P("@Person", personID), P("@Class", licenseClassID));

        public static int AddNew(int applicationID, int driverID, int licenseClass, DateTime issueDate, DateTime expirationDate,
            string notes, decimal paidFees, bool isActive, byte issueReason, int userID) =>
            Insert(@"INSERT INTO Licenses (ApplicationID, DriverID, LicenseClass, IssueDate, ExpirationDate, Notes, PaidFees, IsActive, IssueReason, CreatedByUserID)
                     VALUES (@App, @Driver, @Class, @Issue, @Exp, @Notes, @Fees, @Active, @Reason, @User)",
                P("@App", applicationID), P("@Driver", driverID), P("@Class", licenseClass), P("@Issue", issueDate),
                P("@Exp", expirationDate), P("@Notes", notes), P("@Fees", paidFees), P("@Active", isActive),
                P("@Reason", issueReason), P("@User", userID));

        public static bool Deactivate(int licenseID) =>
            ExecuteNonQuery("UPDATE Licenses SET IsActive = 0 WHERE LicenseID = @ID", P("@ID", licenseID)) > 0;
    }

    public static class clsDetainedLicenseData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM DetainedLicenses_View ORDER BY IsReleased, DetainID DESC");

        public static DataRow GetByID(int detainID) =>
            ExecuteRow("SELECT * FROM DetainedLicenses WHERE DetainID = @ID", P("@ID", detainID));

        public static DataRow GetActiveByLicenseID(int licenseID) =>
            ExecuteRow("SELECT TOP 1 * FROM DetainedLicenses WHERE LicenseID = @ID AND IsReleased = 0 ORDER BY DetainID DESC", P("@ID", licenseID));

        public static int AddNew(int licenseID, DateTime detainDate, decimal fineFees, string reason, int userID) =>
            Insert(@"INSERT INTO DetainedLicenses (LicenseID, DetainDate, FineFees, DetainReason, CreatedByUserID, IsReleased)
                     VALUES (@Lic, @Date, @Fine, @Reason, @User, 0)",
                P("@Lic", licenseID), P("@Date", detainDate), P("@Fine", fineFees), P("@Reason", reason), P("@User", userID));

        public static bool Release(int detainID, int releasedByUserID, int releaseApplicationID) =>
            ExecuteNonQuery(@"UPDATE DetainedLicenses SET IsReleased = 1, ReleaseDate = GETDATE(), ReleasedByUserID = @User,
                                     ReleaseApplicationID = @App WHERE DetainID = @ID",
                P("@ID", detainID), P("@User", releasedByUserID), P("@App", releaseApplicationID)) > 0;
    }

    public static class clsInternationalLicenseData
    {
        public static DataTable GetAll() =>
            ExecuteQuery(@"SELECT il.InternationalLicenseID AS IntLicID, il.ApplicationID AS AppID, il.DriverID,
                                  il.IssuedUsingLocalLicenseID AS LocalLicID, p.NationalNo,
                                  p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
                                  il.IssueDate, il.ExpirationDate, il.IsActive
                           FROM InternationalLicenses il JOIN Drivers d ON d.DriverID = il.DriverID
                           JOIN People p ON p.PersonID = d.PersonID ORDER BY il.InternationalLicenseID DESC");

        public static DataTable GetDriverLicenses(int driverID) =>
            ExecuteQuery(@"SELECT InternationalLicenseID AS IntLicID, ApplicationID AS AppID, IssuedUsingLocalLicenseID AS LocalLicID,
                                  IssueDate, ExpirationDate, IsActive
                           FROM InternationalLicenses WHERE DriverID = @ID ORDER BY IsActive DESC, ExpirationDate DESC", P("@ID", driverID));

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM InternationalLicenses WHERE InternationalLicenseID = @ID", P("@ID", id));

        public static DataRow GetActiveForDriver(int driverID) =>
            ExecuteRow(@"SELECT TOP 1 * FROM InternationalLicenses WHERE DriverID = @ID AND IsActive = 1
                         ORDER BY ExpirationDate DESC", P("@ID", driverID));

        public static int AddNew(int applicationID, int driverID, int localLicenseID, DateTime issueDate, DateTime expirationDate, int userID) =>
            Insert(@"INSERT INTO InternationalLicenses (ApplicationID, DriverID, IssuedUsingLocalLicenseID, IssueDate, ExpirationDate, IsActive, CreatedByUserID)
                     VALUES (@App, @Driver, @Local, @Issue, @Exp, 1, @User)",
                P("@App", applicationID), P("@Driver", driverID), P("@Local", localLicenseID), P("@Issue", issueDate),
                P("@Exp", expirationDate), P("@User", userID));

        public static bool Deactivate(int id) =>
            ExecuteNonQuery("UPDATE InternationalLicenses SET IsActive = 0 WHERE InternationalLicenseID = @ID", P("@ID", id)) > 0;
    }
}
