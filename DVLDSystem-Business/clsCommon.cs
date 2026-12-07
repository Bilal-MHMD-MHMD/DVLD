using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using DVLDSystem_DataAccess;

namespace DVLDSystem_Business
{
    public enum enMode { AddNew, Update }

    public enum enApplicationType
    {
        NewLocalLicense = 1, RenewLicense = 2, ReplaceLostLicense = 3, ReplaceDamagedLicense = 4,
        ReleaseDetainedLicense = 5, NewInternationalLicense = 6, RetakeTest = 7
    }

    public enum enApplicationStatus : byte { New = 1, Cancelled = 2, Completed = 3 }

    public enum enTestType { Vision = 1, Written = 2, Street = 3 }

    public enum enIssueReason : byte { FirstTime = 1, Renew = 2, ReplaceDamaged = 3, ReplaceLost = 4 }

    [Flags]
    public enum enPermissions
    {
        None = 0,
        ManagePeople = 1,
        ManageUsers = 2,
        Applications = 4,          // license services, local/international applications, tests
        LicensesAndDrivers = 8,    // drivers, detain / release, license inquiries
        SystemSettings = 16,       // application types, test types, license classes, settings
        All = -1
    }

    /// <summary>Thrown when a business rule is broken. The message is safe to show to the user.</summary>
    public class clsBusinessException : Exception
    {
        public clsBusinessException(string message) : base(message) { }
    }

    public static class clsUtil
    {
        public static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""));
                var sb = new StringBuilder(64);
                foreach (byte b in bytes) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        public static int AgeOn(DateTime dateOfBirth, DateTime onDate)
        {
            int age = onDate.Year - dateOfBirth.Year;
            if (dateOfBirth.Date > onDate.AddYears(-age).Date) age--;
            return age;
        }

        public static void InTransaction(Action work) => clsDBExecutor.RunInTransaction(work);

        public static bool TestDatabaseConnection(out string error) => DBConnection.TestConnection(out error);

        internal static string Str(DataRow r, string col) => r[col] == DBNull.Value ? null : Convert.ToString(r[col]);
        internal static int? NInt(DataRow r, string col) => r[col] == DBNull.Value ? (int?)null : Convert.ToInt32(r[col]);
        internal static DateTime? NDate(DataRow r, string col) => r[col] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r[col]);
    }

    public class clsCountry
    {
        public int CountryID { get; private set; }
        public string CountryName { get; private set; }

        public static DataTable GetAll() => clsCountryData.GetAll();

        public static clsCountry Find(int id) => FromRow(clsCountryData.GetByID(id));
        public static clsCountry Find(string name) => FromRow(clsCountryData.GetByName(name));

        private static clsCountry FromRow(DataRow r) =>
            r == null ? null : new clsCountry { CountryID = Convert.ToInt32(r["CountryID"]), CountryName = Convert.ToString(r["CountryName"]) };
    }

    public class clsApplicationType
    {
        public int ID { get; private set; }
        public string Title { get; set; }
        public decimal Fees { get; set; }

        public static DataTable GetAll() => clsApplicationTypeData.GetAll();

        public static clsApplicationType Find(int id)
        {
            DataRow r = clsApplicationTypeData.GetByID(id);
            return r == null ? null : new clsApplicationType
            {
                ID = id, Title = Convert.ToString(r["ApplicationTypeTitle"]), Fees = Convert.ToDecimal(r["ApplicationFees"])
            };
        }

        public static clsApplicationType Find(enApplicationType type) => Find((int)type);

        public static decimal FeesOf(enApplicationType type) => Find(type)?.Fees ?? 0;

        public bool Save()
        {
            if (string.IsNullOrWhiteSpace(Title)) throw new clsBusinessException("Title is required.");
            if (Fees < 0) throw new clsBusinessException("Fees cannot be negative.");
            return clsApplicationTypeData.Update(ID, Title.Trim(), Fees);
        }
    }

    public class clsTestType
    {
        public int ID { get; private set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public decimal Fees { get; set; }

        public static DataTable GetAll() => clsTestTypeData.GetAll();

        public static clsTestType Find(int id)
        {
            DataRow r = clsTestTypeData.GetByID(id);
            return r == null ? null : new clsTestType
            {
                ID = id, Title = Convert.ToString(r["TestTypeTitle"]),
                Description = Convert.ToString(r["TestTypeDescription"]), Fees = Convert.ToDecimal(r["TestTypeFees"])
            };
        }

        public static clsTestType Find(enTestType type) => Find((int)type);

        public bool Save()
        {
            if (string.IsNullOrWhiteSpace(Title)) throw new clsBusinessException("Title is required.");
            if (Fees < 0) throw new clsBusinessException("Fees cannot be negative.");
            return clsTestTypeData.Update(ID, Title.Trim(), Description ?? "", Fees);
        }
    }

    public class clsLicenseClass
    {
        public int ID { get; private set; }
        public string ClassName { get; private set; }
        public string ClassDescription { get; private set; }
        public byte MinimumAllowedAge { get; set; }
        public byte DefaultValidityLength { get; set; }
        public decimal ClassFees { get; set; }

        public const int OrdinaryDrivingLicenseClassID = 3;

        public static DataTable GetAll() => clsLicenseClassData.GetAll();

        public static clsLicenseClass Find(int id)
        {
            DataRow r = clsLicenseClassData.GetByID(id);
            return r == null ? null : new clsLicenseClass
            {
                ID = id,
                ClassName = Convert.ToString(r["ClassName"]),
                ClassDescription = Convert.ToString(r["ClassDescription"]),
                MinimumAllowedAge = Convert.ToByte(r["MinimumAllowedAge"]),
                DefaultValidityLength = Convert.ToByte(r["DefaultValidityLength"]),
                ClassFees = Convert.ToDecimal(r["ClassFees"])
            };
        }

        public bool Save()
        {
            if (MinimumAllowedAge < 16 || MinimumAllowedAge > 100) throw new clsBusinessException("Minimum age must be between 16 and 100.");
            if (DefaultValidityLength < 1 || DefaultValidityLength > 50) throw new clsBusinessException("Validity must be between 1 and 50 years.");
            if (ClassFees < 0) throw new clsBusinessException("Fees cannot be negative.");
            return clsLicenseClassData.Update(ID, MinimumAllowedAge, DefaultValidityLength, ClassFees);
        }
    }

    public static class clsSettings
    {
        private const string IntlValidityKey = "InternationalLicenseValidityYears";

        public static int InternationalLicenseValidityYears
        {
            get => int.TryParse(clsSettingsData.Get(IntlValidityKey), out int y) && y > 0 ? y : 1;
            set
            {
                if (value < 1 || value > 10) throw new clsBusinessException("International license validity must be between 1 and 10 years.");
                clsSettingsData.Set(IntlValidityKey, value.ToString());
            }
        }
    }
}
