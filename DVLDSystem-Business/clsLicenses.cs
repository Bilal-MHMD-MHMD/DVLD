using System;
using System.Data;
using DVLDSystem_DataAccess;

namespace DVLDSystem_Business
{
    public class clsDriver
    {
        public int DriverID { get; private set; }
        public int PersonID { get; private set; }
        public int CreatedByUserID { get; private set; }
        public DateTime CreatedDate { get; private set; }

        private clsPerson _person;
        public clsPerson Person => _person ?? (_person = clsPerson.Find(PersonID));

        public static DataTable GetAll() => clsDriverData.GetAll();

        public static clsDriver Find(int driverID) => FromRow(clsDriverData.GetByID(driverID));
        public static clsDriver FindByPersonID(int personID) => FromRow(clsDriverData.GetByPersonID(personID));

        private static clsDriver FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsDriver
            {
                DriverID = Convert.ToInt32(r["DriverID"]),
                PersonID = Convert.ToInt32(r["PersonID"]),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"]),
                CreatedDate = Convert.ToDateTime(r["CreatedDate"])
            };
        }

        /// <summary>A person becomes a driver once, the first time any license is issued to them.</summary>
        internal static clsDriver CreateNew(int personID, int userID)
        {
            int id = clsDriverData.AddNew(personID, userID);
            if (id == -1) throw new clsBusinessException("Could not create the driver record.");
            return Find(id);
        }

        public DataTable GetLocalLicenses() => clsLicenseData.GetDriverLicenses(DriverID);
        public DataTable GetInternationalLicenses() => clsInternationalLicenseData.GetDriverLicenses(DriverID);
    }

    public class clsLicense
    {
        public int LicenseID { get; private set; }
        public int ApplicationID { get; private set; }
        public int DriverID { get; private set; }
        public int LicenseClassID { get; private set; }
        public DateTime IssueDate { get; private set; }
        public DateTime ExpirationDate { get; private set; }
        public string Notes { get; private set; }
        public decimal PaidFees { get; private set; }
        public bool IsActive { get; private set; }
        public enIssueReason IssueReason { get; private set; }
        public int CreatedByUserID { get; private set; }

        private clsDriver _driver; private clsLicenseClass _class;
        public clsDriver Driver => _driver ?? (_driver = clsDriver.Find(DriverID));
        public clsLicenseClass LicenseClass => _class ?? (_class = clsLicenseClass.Find(LicenseClassID));

        public bool IsExpired => ExpirationDate.Date < DateTime.Today;
        public clsDetainedLicense ActiveDetain => clsDetainedLicense.FindActiveByLicenseID(LicenseID);
        public bool IsDetained => ActiveDetain != null;

        public string IssueReasonText
        {
            get
            {
                switch (IssueReason)
                {
                    case enIssueReason.FirstTime: return "First Time";
                    case enIssueReason.Renew: return "Renew";
                    case enIssueReason.ReplaceDamaged: return "Replacement for Damaged";
                    default: return "Replacement for Lost";
                }
            }
        }

        public static clsLicense Find(int licenseID)
        {
            DataRow r = clsLicenseData.GetByID(licenseID);
            if (r == null) return null;
            return new clsLicense
            {
                LicenseID = licenseID,
                ApplicationID = Convert.ToInt32(r["ApplicationID"]),
                DriverID = Convert.ToInt32(r["DriverID"]),
                LicenseClassID = Convert.ToInt32(r["LicenseClass"]),
                IssueDate = Convert.ToDateTime(r["IssueDate"]),
                ExpirationDate = Convert.ToDateTime(r["ExpirationDate"]),
                Notes = clsUtil.Str(r, "Notes"),
                PaidFees = Convert.ToDecimal(r["PaidFees"]),
                IsActive = Convert.ToBoolean(r["IsActive"]),
                IssueReason = (enIssueReason)Convert.ToByte(r["IssueReason"]),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"])
            };
        }

        private void RequireActive()
        {
            if (!IsActive) throw new clsBusinessException("This license is not active (it was replaced or renewed). Use the driver's current license.");
        }

        private void RequireNotDetained()
        {
            if (IsDetained) throw new clsBusinessException("This license is detained. Release it first.");
        }

        /// <summary>Renew service: the license must be expired. Fees = renew application + vision test + class fees.</summary>
        public clsLicense Renew(bool visionTestPassed, string notes, int userID)
        {
            RequireActive();
            RequireNotDetained();
            if (!IsExpired) throw new clsBusinessException($"This license is not expired yet. It expires on {ExpirationDate:dd/MMM/yyyy}.");
            if (!visionTestPassed) throw new clsBusinessException("The applicant must pass the vision test before renewing.");

            int newID = -1;
            clsUtil.InTransaction(() =>
            {
                clsApplication app = clsApplication.CreateCompleted(Driver.PersonID, enApplicationType.RenewLicense, userID);
                app.PaidFees += clsTestType.Find(enTestType.Vision).Fees;
                app.Save();
                newID = clsLicenseData.AddNew(app.ApplicationID, DriverID, LicenseClassID, DateTime.Now,
                    DateTime.Now.AddYears(LicenseClass.DefaultValidityLength), notes, LicenseClass.ClassFees, true,
                    (byte)enIssueReason.Renew, userID);
                clsLicenseData.Deactivate(LicenseID);
            });
            IsActive = false;
            return Find(newID);
        }

        /// <summary>Replacement for a lost or damaged license. The new license keeps the same expiration date.</summary>
        public clsLicense Replace(enIssueReason reason, int userID)
        {
            if (reason != enIssueReason.ReplaceDamaged && reason != enIssueReason.ReplaceLost)
                throw new ArgumentException("Reason must be ReplaceDamaged or ReplaceLost.");
            RequireActive();
            RequireNotDetained();
            if (IsExpired) throw new clsBusinessException("This license is expired. Use the renew service instead.");

            var appType = reason == enIssueReason.ReplaceLost ? enApplicationType.ReplaceLostLicense : enApplicationType.ReplaceDamagedLicense;
            int newID = -1;
            clsUtil.InTransaction(() =>
            {
                clsApplication app = clsApplication.CreateCompleted(Driver.PersonID, appType, userID);
                newID = clsLicenseData.AddNew(app.ApplicationID, DriverID, LicenseClassID, DateTime.Now, ExpirationDate,
                    Notes, 0, true, (byte)reason, userID);
                clsLicenseData.Deactivate(LicenseID);
            });
            IsActive = false;
            return Find(newID);
        }

        public clsDetainedLicense Detain(decimal fineFees, string reason, int userID)
        {
            RequireActive();
            RequireNotDetained();
            if (fineFees < 0) throw new clsBusinessException("Fine fees cannot be negative.");
            if (string.IsNullOrWhiteSpace(reason)) throw new clsBusinessException("Please enter the reason for detaining the license.");
            int id = clsDetainedLicenseData.AddNew(LicenseID, DateTime.Now, fineFees, reason.Trim(), userID);
            return clsDetainedLicense.Find(id);
        }

        /// <summary>Release service: the applicant pays the release application fees plus the fine.</summary>
        public clsDetainedLicense Release(int userID)
        {
            clsDetainedLicense detain = ActiveDetain;
            if (detain == null) throw new clsBusinessException("This license is not detained.");
            clsUtil.InTransaction(() =>
            {
                clsApplication app = clsApplication.CreateCompleted(Driver.PersonID, enApplicationType.ReleaseDetainedLicense, userID);
                clsDetainedLicenseData.Release(detain.DetainID, userID, app.ApplicationID);
            });
            return clsDetainedLicense.Find(detain.DetainID);
        }
    }

    public class clsDetainedLicense
    {
        public int DetainID { get; private set; }
        public int LicenseID { get; private set; }
        public DateTime DetainDate { get; private set; }
        public decimal FineFees { get; private set; }
        public string DetainReason { get; private set; }
        public int CreatedByUserID { get; private set; }
        public bool IsReleased { get; private set; }
        public DateTime? ReleaseDate { get; private set; }
        public int? ReleasedByUserID { get; private set; }
        public int? ReleaseApplicationID { get; private set; }

        public static DataTable GetAll() => clsDetainedLicenseData.GetAll();

        public static clsDetainedLicense Find(int id) => FromRow(clsDetainedLicenseData.GetByID(id));
        public static clsDetainedLicense FindActiveByLicenseID(int licenseID) => FromRow(clsDetainedLicenseData.GetActiveByLicenseID(licenseID));

        private static clsDetainedLicense FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsDetainedLicense
            {
                DetainID = Convert.ToInt32(r["DetainID"]),
                LicenseID = Convert.ToInt32(r["LicenseID"]),
                DetainDate = Convert.ToDateTime(r["DetainDate"]),
                FineFees = Convert.ToDecimal(r["FineFees"]),
                DetainReason = Convert.ToString(r["DetainReason"]),
                CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"]),
                IsReleased = Convert.ToBoolean(r["IsReleased"]),
                ReleaseDate = clsUtil.NDate(r, "ReleaseDate"),
                ReleasedByUserID = clsUtil.NInt(r, "ReleasedByUserID"),
                ReleaseApplicationID = clsUtil.NInt(r, "ReleaseApplicationID")
            };
        }
    }

    public class clsInternationalLicense
    {
        public int InternationalLicenseID { get; private set; }
        public int ApplicationID { get; private set; }
        public int DriverID { get; private set; }
        public int IssuedUsingLocalLicenseID { get; private set; }
        public DateTime IssueDate { get; private set; }
        public DateTime ExpirationDate { get; private set; }
        public bool IsActive { get; private set; }
        public int CreatedByUserID { get; private set; }

        private clsDriver _driver;
        public clsDriver Driver => _driver ?? (_driver = clsDriver.Find(DriverID));

        public static DataTable GetAll() => clsInternationalLicenseData.GetAll();

        public static clsInternationalLicense Find(int id)
        {
            DataRow r = clsInternationalLicenseData.GetByID(id);
            return r == null ? null : FromRow(r);
        }

        public static clsInternationalLicense FindActiveForDriver(int driverID)
        {
            DataRow r = clsInternationalLicenseData.GetActiveForDriver(driverID);
            return r == null ? null : FromRow(r);
        }

        private static clsInternationalLicense FromRow(DataRow r) => new clsInternationalLicense
        {
            InternationalLicenseID = Convert.ToInt32(r["InternationalLicenseID"]),
            ApplicationID = Convert.ToInt32(r["ApplicationID"]),
            DriverID = Convert.ToInt32(r["DriverID"]),
            IssuedUsingLocalLicenseID = Convert.ToInt32(r["IssuedUsingLocalLicenseID"]),
            IssueDate = Convert.ToDateTime(r["IssueDate"]),
            ExpirationDate = Convert.ToDateTime(r["ExpirationDate"]),
            IsActive = Convert.ToBoolean(r["IsActive"]),
            CreatedByUserID = Convert.ToInt32(r["CreatedByUserID"])
        };

        public bool IsExpired => ExpirationDate.Date < DateTime.Today;

        /// <summary>Issues an international license from an ordinary (class 3) local license.
        /// Any currently active international license of the driver is cancelled first (history is kept).</summary>
        public static clsInternationalLicense IssueNew(int localLicenseID, int userID)
        {
            clsLicense local = clsLicense.Find(localLicenseID);
            if (local == null) throw new clsBusinessException("Local license not found.");
            if (local.LicenseClassID != clsLicenseClass.OrdinaryDrivingLicenseClassID)
                throw new clsBusinessException("International licenses are only issued for holders of a Class 3 (ordinary driving) license.");
            if (!local.IsActive) throw new clsBusinessException("The local license is not active.");
            if (local.IsExpired) throw new clsBusinessException("The local license is expired.");
            if (local.IsDetained) throw new clsBusinessException("The local license is detained.");

            int newID = -1;
            clsUtil.InTransaction(() =>
            {
                clsInternationalLicense current = FindActiveForDriver(local.DriverID);
                if (current != null) clsInternationalLicenseData.Deactivate(current.InternationalLicenseID);

                clsApplication app = clsApplication.CreateCompleted(local.Driver.PersonID, enApplicationType.NewInternationalLicense, userID);
                newID = clsInternationalLicenseData.AddNew(app.ApplicationID, local.DriverID, localLicenseID, DateTime.Now,
                    DateTime.Now.AddYears(clsSettings.InternationalLicenseValidityYears), userID);
            });
            return Find(newID);
        }
    }
}
