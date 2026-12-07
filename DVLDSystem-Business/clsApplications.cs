using System;
using System.Data;
using DVLDSystem_DataAccess;

namespace DVLDSystem_Business
{
    public class clsApplication
    {
        public enMode Mode { get; private set; } = enMode.AddNew;

        public int ApplicationID { get; private set; } = -1;
        public int ApplicantPersonID { get; set; } = -1;
        public DateTime ApplicationDate { get; set; } = DateTime.Now;
        public enApplicationType ApplicationType { get; set; }
        public enApplicationStatus Status { get; set; } = enApplicationStatus.New;
        public DateTime LastStatusDate { get; set; } = DateTime.Now;
        public decimal PaidFees { get; set; }
        public int CreatedByUserID { get; set; } = -1;

        public string StatusText => Status.ToString();

        private clsPerson _person; private clsApplicationType _type; private clsUser _user;
        public clsPerson ApplicantPerson => _person ?? (_person = clsPerson.Find(ApplicantPersonID));
        public clsApplicationType ApplicationTypeInfo => _type ?? (_type = clsApplicationType.Find(ApplicationType));
        public clsUser CreatedByUser => _user ?? (_user = clsUser.Find(CreatedByUserID));

        public static DataTable GetAll() => clsApplicationData.GetAll();

        public static clsApplication Find(int applicationID)
        {
            DataRow r = clsApplicationData.GetByID(applicationID);
            if (r == null) return null;
            return new clsApplication
            {
                Mode = enMode.Update,
                ApplicationID = applicationID,
                ApplicantPersonID = Convert.ToInt32(r["ApplicantPersonID"]),
                ApplicationDate = Convert.ToDateTime(r["ApplicationDate"]),
                ApplicationType = (enApplicationType)Convert.ToInt32(r["ApplicationTypeID"]),
                Status = (enApplicationStatus)Convert.ToByte(r["ApplicationStatus"]),
                LastStatusDate = Convert.ToDateTime(r["LastStatusDate"]),
                PaidFees = Convert.ToDecimal(r["PaidFees"]),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"])
            };
        }

        public bool Save()
        {
            if (Mode == enMode.AddNew)
            {
                ApplicationID = clsApplicationData.AddNew(ApplicantPersonID, ApplicationDate, (int)ApplicationType,
                    (byte)Status, LastStatusDate, PaidFees, CreatedByUserID);
                if (ApplicationID == -1) return false;
                Mode = enMode.Update;
                return true;
            }
            return clsApplicationData.Update(ApplicationID, ApplicantPersonID, ApplicationDate, (int)ApplicationType,
                (byte)Status, LastStatusDate, PaidFees, CreatedByUserID);
        }

        /// <summary>Creates and saves an application for a service that is paid and completed immediately
        /// (renew, replacement, release, international, retake test).</summary>
        public static clsApplication CreateCompleted(int personID, enApplicationType type, int userID)
        {
            var app = new clsApplication
            {
                ApplicantPersonID = personID,
                ApplicationDate = DateTime.Now,
                ApplicationType = type,
                Status = enApplicationStatus.Completed,
                LastStatusDate = DateTime.Now,
                PaidFees = clsApplicationType.FeesOf(type),
                CreatedByUserID = userID
            };
            if (!app.Save()) throw new clsBusinessException("Could not save the application.");
            return app;
        }

        public bool SetStatus(enApplicationStatus status)
        {
            if (!clsApplicationData.UpdateStatus(ApplicationID, (byte)status)) return false;
            Status = status;
            LastStatusDate = DateTime.Now;
            return true;
        }

        public void Cancel()
        {
            if (Status != enApplicationStatus.New) throw new clsBusinessException("Only new applications can be cancelled.");
            SetStatus(enApplicationStatus.Cancelled);
        }

        /// <summary>Returns the ID of an unfinished application of this type for the person, or -1.</summary>
        public static int GetActiveApplicationID(int personID, enApplicationType type, int licenseClassID = -1) =>
            clsApplicationData.GetActiveApplicationID(personID, (int)type, licenseClassID);
    }

    public class clsLocalDrivingLicenseApplication
    {
        public int LocalDrivingLicenseApplicationID { get; private set; } = -1;
        public int LicenseClassID { get; private set; }
        public clsApplication Application { get; private set; }

        public int ApplicationID => Application.ApplicationID;
        public clsPerson Person => Application.ApplicantPerson;

        private clsLicenseClass _class;
        public clsLicenseClass LicenseClass => _class ?? (_class = clsLicenseClass.Find(LicenseClassID));

        public static DataTable GetAll() => clsLocalDrivingLicenseApplicationData.GetAll();

        public static clsLocalDrivingLicenseApplication Find(int id) => FromRow(clsLocalDrivingLicenseApplicationData.GetByID(id));
        public static clsLocalDrivingLicenseApplication FindByApplicationID(int appID) => FromRow(clsLocalDrivingLicenseApplicationData.GetByApplicationID(appID));

        private static clsLocalDrivingLicenseApplication FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsLocalDrivingLicenseApplication
            {
                LocalDrivingLicenseApplicationID = Convert.ToInt32(r["LocalDrivingLicenseApplicationID"]),
                LicenseClassID = Convert.ToInt32(r["LicenseClassID"]),
                Application = clsApplication.Find(Convert.ToInt32(r["ApplicationID"]))
            };
        }

        private static void ValidateEligibility(clsPerson person, clsLicenseClass licenseClass, int exceptApplicationID)
        {
            if (person == null) throw new clsBusinessException("Please select a person.");
            if (licenseClass == null) throw new clsBusinessException("Please select a license class.");

            if (person.Age < licenseClass.MinimumAllowedAge)
                throw new clsBusinessException($"The applicant is {person.Age} years old. The minimum age for '{licenseClass.ClassName}' is {licenseClass.MinimumAllowedAge}.");

            if (clsLicenseData.PersonHasLicenseOfClass(person.PersonID, licenseClass.ID))
                throw new clsBusinessException($"This person already has a license of class '{licenseClass.ClassName}'.");

            int activeID = clsApplication.GetActiveApplicationID(person.PersonID, enApplicationType.NewLocalLicense, licenseClass.ID);
            if (activeID != -1 && activeID != exceptApplicationID)
                throw new clsBusinessException($"This person already has an unfinished application (ID {activeID}) for this license class.");
        }

        public static clsLocalDrivingLicenseApplication CreateNew(int personID, int licenseClassID, int userID)
        {
            clsPerson person = clsPerson.Find(personID);
            clsLicenseClass licenseClass = clsLicenseClass.Find(licenseClassID);
            ValidateEligibility(person, licenseClass, -1);

            int newID = -1;
            clsUtil.InTransaction(() =>
            {
                var app = new clsApplication
                {
                    ApplicantPersonID = personID,
                    ApplicationType = enApplicationType.NewLocalLicense,
                    Status = enApplicationStatus.New,
                    PaidFees = clsApplicationType.FeesOf(enApplicationType.NewLocalLicense),
                    CreatedByUserID = userID
                };
                if (!app.Save()) throw new clsBusinessException("Could not save the application.");
                newID = clsLocalDrivingLicenseApplicationData.AddNew(app.ApplicationID, licenseClassID);
            });
            return Find(newID);
        }

        public void ChangeLicenseClass(int newClassID)
        {
            if (newClassID == LicenseClassID) return;
            if (Application.Status != enApplicationStatus.New) throw new clsBusinessException("Only new applications can be edited.");
            if (clsLocalDrivingLicenseApplicationData.HasAnyAppointment(LocalDrivingLicenseApplicationID))
                throw new clsBusinessException("The license class cannot be changed after tests have been scheduled.");
            ValidateEligibility(Person, clsLicenseClass.Find(newClassID), ApplicationID);
            clsLocalDrivingLicenseApplicationData.Update(LocalDrivingLicenseApplicationID, ApplicationID, newClassID);
            LicenseClassID = newClassID;
            _class = null;
        }

        public void Delete()
        {
            if (Application.Status == enApplicationStatus.Completed) throw new clsBusinessException("Completed applications cannot be deleted.");
            if (clsLocalDrivingLicenseApplicationData.HasAnyAppointment(LocalDrivingLicenseApplicationID))
                throw new clsBusinessException("This application has test appointments and cannot be deleted. Cancel it instead.");
            clsUtil.InTransaction(() =>
            {
                clsLocalDrivingLicenseApplicationData.Delete(LocalDrivingLicenseApplicationID);
                clsApplicationData.Delete(ApplicationID);
            });
        }

        public void Cancel() => Application.Cancel();

        // ---------------- Tests ----------------
        public bool HasPassedTest(enTestType t) => clsLocalDrivingLicenseApplicationData.HasPassedTest(LocalDrivingLicenseApplicationID, (int)t);
        public bool HasAttendedTest(enTestType t) => clsLocalDrivingLicenseApplicationData.HasAttendedTest(LocalDrivingLicenseApplicationID, (int)t);
        public int TrialsCount(enTestType t) => clsLocalDrivingLicenseApplicationData.GetTrialsCount(LocalDrivingLicenseApplicationID, (int)t);
        public bool HasActiveAppointment(enTestType t) => clsLocalDrivingLicenseApplicationData.HasActiveAppointment(LocalDrivingLicenseApplicationID, (int)t);
        public int PassedTestsCount => clsLocalDrivingLicenseApplicationData.GetPassedTestsCount(LocalDrivingLicenseApplicationID);
        public bool HasPassedAllTests => PassedTestsCount == 3;

        public DataTable GetAppointments(enTestType t) => clsTestAppointmentData.GetForApplication(LocalDrivingLicenseApplicationID, (int)t);

        /// <summary>Returns null when a new appointment may be scheduled, otherwise the reason it may not.</summary>
        public string CannotScheduleReason(enTestType t)
        {
            if (Application.Status != enApplicationStatus.New) return "The application is not active (it is cancelled or completed).";
            if (t != enTestType.Vision && !HasPassedTest(t - 1)) return $"The applicant must pass the {clsTestType.Find(t - 1).Title} first.";
            if (HasPassedTest(t)) return "The applicant already passed this test.";
            if (HasActiveAppointment(t)) return "The applicant already has an open appointment for this test.";
            return null;
        }

        /// <summary>Total fees for a new appointment: test fees, plus retake fees if this is a retake.</summary>
        public decimal GetScheduleFees(enTestType t, out decimal retakeFees)
        {
            retakeFees = HasAttendedTest(t) ? clsApplicationType.FeesOf(enApplicationType.RetakeTest) : 0;
            return clsTestType.Find(t).Fees;
        }

        public clsTestAppointment ScheduleTest(enTestType t, DateTime date, int userID)
        {
            string reason = CannotScheduleReason(t);
            if (reason != null) throw new clsBusinessException(reason);
            if (date.Date < DateTime.Today) throw new clsBusinessException("The appointment date cannot be in the past.");

            decimal testFees = GetScheduleFees(t, out decimal retakeFees);
            bool isRetake = retakeFees > 0;
            int appointmentID = -1;

            clsUtil.InTransaction(() =>
            {
                int? retakeAppID = null;
                if (isRetake)
                    retakeAppID = clsApplication.CreateCompleted(Person.PersonID, enApplicationType.RetakeTest, userID).ApplicationID;
                appointmentID = clsTestAppointmentData.AddNew((int)t, LocalDrivingLicenseApplicationID, date, testFees, userID, retakeAppID);
            });
            return clsTestAppointment.Find(appointmentID);
        }

        // ---------------- License ----------------
        public int GetIssuedLicenseID()
        {
            DataRow r = clsLicenseData.GetByApplicationID(ApplicationID);
            return r == null ? -1 : Convert.ToInt32(r["LicenseID"]);
        }

        public clsLicense IssueLicenseForTheFirstTime(string notes, int userID)
        {
            if (Application.Status != enApplicationStatus.New) throw new clsBusinessException("The application is not active.");
            if (!HasPassedAllTests) throw new clsBusinessException("The applicant must pass all three tests first.");
            if (GetIssuedLicenseID() != -1) throw new clsBusinessException("A license was already issued for this application.");

            int licenseID = -1;
            clsUtil.InTransaction(() =>
            {
                clsDriver driver = clsDriver.FindByPersonID(Person.PersonID) ?? clsDriver.CreateNew(Person.PersonID, userID);
                licenseID = clsLicenseData.AddNew(ApplicationID, driver.DriverID, LicenseClassID, DateTime.Now,
                    DateTime.Now.AddYears(LicenseClass.DefaultValidityLength), notes, LicenseClass.ClassFees, true,
                    (byte)enIssueReason.FirstTime, userID);
                Application.SetStatus(enApplicationStatus.Completed);
            });
            return clsLicense.Find(licenseID);
        }
    }

    public class clsTestAppointment
    {
        public int TestAppointmentID { get; private set; }
        public enTestType TestType { get; private set; }
        public int LocalDrivingLicenseApplicationID { get; private set; }
        public DateTime AppointmentDate { get; private set; }
        public decimal PaidFees { get; private set; }
        public int CreatedByUserID { get; private set; }
        public bool IsLocked { get; private set; }
        public int? RetakeTestApplicationID { get; private set; }

        public decimal RetakeFees => RetakeTestApplicationID.HasValue ? clsApplication.Find(RetakeTestApplicationID.Value).PaidFees : 0;

        public static clsTestAppointment Find(int id)
        {
            DataRow r = clsTestAppointmentData.GetByID(id);
            if (r == null) return null;
            return new clsTestAppointment
            {
                TestAppointmentID = id,
                TestType = (enTestType)Convert.ToInt32(r["TestTypeID"]),
                LocalDrivingLicenseApplicationID = Convert.ToInt32(r["LocalDrivingLicenseApplicationID"]),
                AppointmentDate = Convert.ToDateTime(r["AppointmentDate"]),
                PaidFees = Convert.ToDecimal(r["PaidFees"]),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"]),
                IsLocked = Convert.ToBoolean(r["IsLocked"]),
                RetakeTestApplicationID = clsUtil.NInt(r, "RetakeTestApplicationID")
            };
        }

        public clsTest Test => clsTest.FindByAppointmentID(TestAppointmentID);

        public void ChangeDate(DateTime date)
        {
            if (IsLocked) throw new clsBusinessException("This appointment is locked because the test was already taken.");
            if (date.Date < DateTime.Today) throw new clsBusinessException("The appointment date cannot be in the past.");
            clsTestAppointmentData.UpdateDate(TestAppointmentID, date);
            AppointmentDate = date;
        }

        public clsTest TakeTest(bool passed, byte? score, string notes, int userID)
        {
            if (IsLocked) throw new clsBusinessException("This test was already taken.");
            if (score.HasValue && score.Value > 100) throw new clsBusinessException("Score must be between 0 and 100.");
            int testID = -1;
            clsUtil.InTransaction(() =>
            {
                testID = clsTestData.AddNew(TestAppointmentID, passed, score, notes, userID);
                clsTestAppointmentData.Lock(TestAppointmentID);
            });
            IsLocked = true;
            return clsTest.Find(testID);
        }
    }

    public class clsTest
    {
        public int TestID { get; private set; }
        public int TestAppointmentID { get; private set; }
        public bool Passed { get; private set; }
        public byte? Score { get; private set; }
        public string Notes { get; private set; }
        public int CreatedByUserID { get; private set; }
        public DateTime CreatedDate { get; private set; }

        public static clsTest Find(int testID) => FromRow(clsTestData.GetByID(testID));
        public static clsTest FindByAppointmentID(int appointmentID) => FromRow(clsTestData.GetByAppointmentID(appointmentID));

        private static clsTest FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsTest
            {
                TestID = Convert.ToInt32(r["TestID"]),
                TestAppointmentID = Convert.ToInt32(r["TestAppointmentID"]),
                Passed = Convert.ToBoolean(r["TestResult"]),
                Score = r["Score"] == DBNull.Value ? (byte?)null : Convert.ToByte(r["Score"]),
                Notes = clsUtil.Str(r, "Notes"),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"]),
                CreatedDate = Convert.ToDateTime(r["CreatedDate"])
            };
        }

        public clsTestAppointment Appointment => clsTestAppointment.Find(TestAppointmentID);

        /// <summary>Retake service: checks that this failed test can be retaken and returns its application.</summary>
        public clsLocalDrivingLicenseApplication GetApplicationForRetake()
        {
            if (Passed) throw new clsBusinessException("This test was passed. Only a failed test can be retaken.");
            clsTestAppointment appt = Appointment;
            clsLocalDrivingLicenseApplication app = clsLocalDrivingLicenseApplication.Find(appt.LocalDrivingLicenseApplicationID);
            string reason = app.CannotScheduleReason(appt.TestType);
            if (reason != null) throw new clsBusinessException(reason);
            return app;
        }
    }
}
