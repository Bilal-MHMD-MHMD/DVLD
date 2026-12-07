using System;
using DVLDSystem_Business;
using DVLDSystem_DataAccess;

namespace TestProject
{
    /// <summary>
    /// End-to-end test of the DVLD business rules against the real DVLD database.
    /// Everything runs inside ONE transaction that is rolled back at the end, so no data is left behind.
    /// </summary>
    internal class Program
    {
        private static int _passed, _failed;

        private class Rollback : Exception { }

        private static int Main()
        {
            try
            {
                clsDBExecutor.RunInTransaction(() =>
                {
                    Run();
                    throw new Rollback();
                });
            }
            catch (Rollback) { }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("CRASH: " + ex);
            }

            Console.WriteLine();
            Console.WriteLine($"Passed: {_passed}   Failed: {_failed}   (all test data rolled back)");
            return _failed == 0 ? 0 : 1;
        }

        private static void Check(string name, bool ok)
        {
            if (ok) _passed++; else _failed++;
            Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + name);
        }

        private static void Fails(string name, Action a)
        {
            try { a(); Check(name + " (expected a rule violation)", false); }
            catch (clsBusinessException ex) { Check(name + "  -> " + ex.Message, true); }
        }

        private static void Run()
        {
            Console.WriteLine("== Login");
            clsUser admin = clsUser.Login("admin", "admin123");
            Check("admin can log in", admin != null && admin.IsActive);
            Check("wrong password is rejected", clsUser.Login("admin", "wrong") == null);
            int uid = admin.UserID;

            Console.WriteLine("== People");
            int countryID = Convert.ToInt32(clsCountry.GetAll().Rows[0]["CountryID"]);
            var p = new clsPerson
            {
                NationalNo = "T" + (DateTime.Now.Ticks % 100000000), FirstName = "Ali", SecondName = "Omar", LastName = "Saleh",
                DateOfBirth = DateTime.Today.AddYears(-20), Gender = 0, Address = "Amman", Phone = "0790000000",
                Email = "ali@test.com", NationalityCountryID = countryID
            };
            Check("add person", p.Save() && p.PersonID > 0);
            var dup = new clsPerson
            {
                NationalNo = p.NationalNo, FirstName = "X", SecondName = "Y", LastName = "Z", DateOfBirth = DateTime.Today.AddYears(-30),
                Address = "A", Phone = "1", NationalityCountryID = countryID
            };
            Fails("duplicate National No", () => dup.Save());
            Check("find by national no", clsPerson.Find(p.NationalNo)?.PersonID == p.PersonID);

            Console.WriteLine("== Users");
            var u = new clsUser { PersonID = p.PersonID, UserName = "admin" };
            u.SetPassword("1234");
            Fails("duplicate user name", () => u.Save());
            u.UserName = "ali_test";
            Check("add user", u.Save());
            u.IsActive = false; u.Save();
            Check("frozen user flag saved", clsUser.Find(u.UserID).IsActive == false);
            Fails("same person cannot be two users", () => { var u2 = new clsUser { PersonID = p.PersonID, UserName = "ali2" }; u2.SetPassword("1234"); u2.Save(); });

            Console.WriteLine("== New local license application");
            Fails("age check (class 4 needs 21)", () => clsLocalDrivingLicenseApplication.CreateNew(p.PersonID, 4, uid));
            var app = clsLocalDrivingLicenseApplication.CreateNew(p.PersonID, 3, uid);
            Check("application created with fees 5", app != null && app.Application.PaidFees == clsApplicationType.FeesOf(enApplicationType.NewLocalLicense));
            Fails("second open application for same class", () => clsLocalDrivingLicenseApplication.CreateNew(p.PersonID, 3, uid));

            Console.WriteLine("== Tests in order");
            Fails("cannot schedule written before vision", () => app.ScheduleTest(enTestType.Written, DateTime.Today.AddDays(1), uid));
            var a1 = app.ScheduleTest(enTestType.Vision, DateTime.Today.AddDays(1), uid);
            Check("vision appointment, no retake fee", a1 != null && a1.RetakeTestApplicationID == null && a1.PaidFees == 10);
            Fails("no second appointment while one is open", () => app.ScheduleTest(enTestType.Vision, DateTime.Today.AddDays(2), uid));
            clsTest failed = a1.TakeTest(false, null, "needs glasses", uid);
            Fails("locked appointment cannot be taken again", () => a1.TakeTest(true, null, null, uid));
            Check("cannot issue license yet", !app.HasPassedAllTests);

            Console.WriteLine("== Retake service");
            Check("retake allowed for failed test", failed.GetApplicationForRetake().LocalDrivingLicenseApplicationID == app.LocalDrivingLicenseApplicationID);
            var a2 = app.ScheduleTest(enTestType.Vision, DateTime.Today.AddDays(3), uid);
            Check("retake creates a retake application (5$)", a2.RetakeTestApplicationID.HasValue && a2.RetakeFees == 5);
            clsTest passedVision = a2.TakeTest(true, null, null, uid);
            Fails("passed test cannot be retaken", () => passedVision.GetApplicationForRetake());
            Fails("already passed vision", () => app.ScheduleTest(enTestType.Vision, DateTime.Today.AddDays(3), uid));
            app.ScheduleTest(enTestType.Written, DateTime.Today, uid);
            Fails("score above 100 rejected", () => clsTestAppointment.Find(clsLocalDrivingLicenseApplication.Find(app.LocalDrivingLicenseApplicationID)
                .GetAppointments(enTestType.Written).Rows[0].Field<int>("AppointmentID")).TakeTest(true, 150, null, uid));
            clsTestAppointment.Find(app.GetAppointments(enTestType.Written).Rows[0].Field<int>("AppointmentID")).TakeTest(true, 85, null, uid);
            app.ScheduleTest(enTestType.Street, DateTime.Today, uid);
            clsTestAppointment.Find(app.GetAppointments(enTestType.Street).Rows[0].Field<int>("AppointmentID")).TakeTest(true, null, null, uid);
            Check("passed all 3 tests", app.HasPassedAllTests);

            Console.WriteLine("== Issue license (first time)");
            clsLicense lic = app.IssueLicenseForTheFirstTime("must wear glasses", uid);
            Check("license issued, 10 years", lic != null && lic.ExpirationDate.Year == DateTime.Now.Year + 10 && lic.IsActive);
            Check("person became a driver", clsDriver.FindByPersonID(p.PersonID)?.DriverID == lic.DriverID);
            Check("application completed", clsApplication.Find(app.ApplicationID).Status == enApplicationStatus.Completed);
            Fails("cannot issue twice", () => clsLocalDrivingLicenseApplication.Find(app.LocalDrivingLicenseApplicationID).IssueLicenseForTheFirstTime(null, uid));
            Fails("cannot apply again for a class already held", () => clsLocalDrivingLicenseApplication.CreateNew(p.PersonID, 3, uid));
            Check("can apply for another class (class 1)", clsLocalDrivingLicenseApplication.CreateNew(p.PersonID, 1, uid) != null);

            Console.WriteLine("== Renew / replace");
            Fails("cannot renew a license that is not expired", () => lic.Renew(true, null, uid));
            clsLicense rep = lic.Replace(enIssueReason.ReplaceDamaged, uid);
            Check("replacement issued, old deactivated", rep.IsActive && !clsLicense.Find(lic.LicenseID).IsActive && rep.ExpirationDate == lic.ExpirationDate);
            Fails("old license cannot be used again", () => clsLicense.Find(lic.LicenseID).Replace(enIssueReason.ReplaceLost, uid));

            clsDBExecutor.ExecuteNonQuery("UPDATE Licenses SET ExpirationDate = DATEADD(day,-1,GETDATE()) WHERE LicenseID = @ID", clsDBExecutor.P("@ID", rep.LicenseID));
            rep = clsLicense.Find(rep.LicenseID);
            Fails("renew needs the vision test", () => rep.Renew(false, null, uid));
            Fails("expired license cannot get international", () => clsInternationalLicense.IssueNew(rep.LicenseID, uid));
            clsLicense renewed = rep.Renew(true, "renewed", uid);
            Check("renewed license issued", renewed.IsActive && renewed.IssueReason == enIssueReason.Renew && !renewed.IsExpired);
            Check("renew fees = renew app + vision test", clsApplication.Find(renewed.ApplicationID).PaidFees == 20);

            Console.WriteLine("== Detain / release");
            clsDetainedLicense d = renewed.Detain(50, "speeding", uid);
            Check("license detained", renewed.IsDetained && d.FineFees == 50);
            Fails("cannot detain twice", () => renewed.Detain(10, "x", uid));
            Fails("lost replacement refused while detained", () => renewed.Replace(enIssueReason.ReplaceLost, uid));
            Fails("international refused while detained", () => clsInternationalLicense.IssueNew(renewed.LicenseID, uid));
            clsDetainedLicense released = renewed.Release(uid);
            Check("license released with release application", released.IsReleased && released.ReleaseApplicationID.HasValue && !renewed.IsDetained);
            Fails("cannot release twice", () => renewed.Release(uid));

            Console.WriteLine("== International license");
            clsInternationalLicense i1 = clsInternationalLicense.IssueNew(renewed.LicenseID, uid);
            Check("international license issued", i1.IsActive && i1.ExpirationDate.Year == DateTime.Now.Year + clsSettings.InternationalLicenseValidityYears);
            clsInternationalLicense i2 = clsInternationalLicense.IssueNew(renewed.LicenseID, uid);
            Check("new international cancels the active one, history kept", i2.IsActive && !clsInternationalLicense.Find(i1.InternationalLicenseID).IsActive);

            Console.WriteLine("== Other rules");
            Fails("linked person cannot be deleted", () => clsPerson.Delete(p.PersonID));
            Check("lists load", clsApplication.GetAll().Rows.Count > 0 && clsDriver.GetAll().Rows.Count > 0 &&
                               clsDetainedLicense.GetAll().Rows.Count > 0 && clsInternationalLicense.GetAll().Rows.Count > 0 &&
                               clsLocalDrivingLicenseApplication.GetAll().Rows.Count > 0 && clsUser.GetAll().Rows.Count > 0);
        }
    }

    internal static class RowExt
    {
        public static T Field<T>(this System.Data.DataRow r, string col) => (T)Convert.ChangeType(r[col], typeof(T));
    }
}
