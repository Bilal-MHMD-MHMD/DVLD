using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using DVLDSystem_DataAccess;

namespace DVLDSystem_Business
{
    public class clsPerson
    {
        public enMode Mode { get; private set; } = enMode.AddNew;

        public int PersonID { get; private set; } = -1;
        public string NationalNo { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string SecondName { get; set; } = "";
        public string ThirdName { get; set; } = "";
        public string LastName { get; set; } = "";
        public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-18);
        public byte Gender { get; set; }              // 0 Male, 1 Female
        public string Address { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public int NationalityCountryID { get; set; } = -1;
        public string ImagePath { get; set; }

        public string FullName =>
            string.Join(" ", new[] { FirstName, SecondName, ThirdName, LastName }).Replace("  ", " ").Trim();

        public string GenderText => Gender == 0 ? "Male" : "Female";
        public int Age => clsUtil.AgeOn(DateOfBirth, DateTime.Today);

        private clsCountry _country;
        public clsCountry Country => _country ?? (_country = clsCountry.Find(NationalityCountryID));

        public static DataTable GetAll() => clsPersonData.GetAll();

        public static clsPerson Find(int personID) => FromRow(clsPersonData.GetByID(personID));
        public static clsPerson Find(string nationalNo) => FromRow(clsPersonData.GetByNationalNo((nationalNo ?? "").Trim()));

        public static bool IsNationalNoUsed(string nationalNo, int exceptPersonID = -1) =>
            clsPersonData.IsNationalNoUsed((nationalNo ?? "").Trim(), exceptPersonID);

        private static clsPerson FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsPerson
            {
                Mode = enMode.Update,
                PersonID = Convert.ToInt32(r["PersonID"]),
                NationalNo = Convert.ToString(r["NationalNo"]),
                FirstName = Convert.ToString(r["FirstName"]),
                SecondName = Convert.ToString(r["SecondName"]),
                ThirdName = clsUtil.Str(r, "ThirdName") ?? "",
                LastName = Convert.ToString(r["LastName"]),
                DateOfBirth = Convert.ToDateTime(r["DateOfBirth"]),
                Gender = Convert.ToByte(r["Gender"]),
                Address = Convert.ToString(r["Address"]),
                Phone = Convert.ToString(r["Phone"]),
                Email = clsUtil.Str(r, "Email") ?? "",
                NationalityCountryID = Convert.ToInt32(r["NationalityCountryID"]),
                ImagePath = clsUtil.Str(r, "ImagePath")
            };
        }

        private void Validate()
        {
            NationalNo = (NationalNo ?? "").Trim();
            if (NationalNo == "") throw new clsBusinessException("National No is required.");
            if (NationalNo.Length > 20 || (FirstName ?? "").Trim().Length > 20 || (SecondName ?? "").Trim().Length > 20 ||
                (ThirdName ?? "").Trim().Length > 20 || (LastName ?? "").Trim().Length > 20 || (Phone ?? "").Trim().Length > 20)
                throw new clsBusinessException("National No, names and phone can be at most 20 characters each.");
            if ((Email ?? "").Trim().Length > 50) throw new clsBusinessException("Email can be at most 50 characters.");
            if ((Address ?? "").Trim().Length > 500) throw new clsBusinessException("Address can be at most 500 characters.");
            if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(SecondName) || string.IsNullOrWhiteSpace(LastName))
                throw new clsBusinessException("First, second and last names are required.");
            if (string.IsNullOrWhiteSpace(Address)) throw new clsBusinessException("Address is required.");
            if (string.IsNullOrWhiteSpace(Phone)) throw new clsBusinessException("Phone is required.");
            if (!string.IsNullOrWhiteSpace(Email) && !Regex.IsMatch(Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new clsBusinessException("Email address is not valid.");
            if (NationalityCountryID <= 0) throw new clsBusinessException("Please choose a nationality.");
            if (DateOfBirth > DateTime.Today.AddYears(-16) || DateOfBirth < new DateTime(1900, 1, 1))
                throw new clsBusinessException("The person must be at least 16 years old.");
            if (IsNationalNoUsed(NationalNo, PersonID))
                throw new clsBusinessException($"National No '{NationalNo}' is already used by another person.");
        }

        public bool Save()
        {
            Validate();
            string third = string.IsNullOrWhiteSpace(ThirdName) ? null : ThirdName.Trim();
            string email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();

            if (Mode == enMode.AddNew)
            {
                PersonID = clsPersonData.AddNew(NationalNo, FirstName.Trim(), SecondName.Trim(), third, LastName.Trim(),
                    DateOfBirth.Date, Gender, Address.Trim(), Phone.Trim(), email, NationalityCountryID, ImagePath);
                if (PersonID == -1) return false;
                Mode = enMode.Update;
                return true;
            }

            _country = null;
            return clsPersonData.Update(PersonID, NationalNo, FirstName.Trim(), SecondName.Trim(), third, LastName.Trim(),
                DateOfBirth.Date, Gender, Address.Trim(), Phone.Trim(), email, NationalityCountryID, ImagePath);
        }

        public static bool Delete(int personID)
        {
            try { return clsPersonData.Delete(personID); }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new clsBusinessException("This person cannot be deleted because they are linked to other data (user, applications or licenses).");
            }
        }
    }

    public class clsUser
    {
        public enMode Mode { get; private set; } = enMode.AddNew;

        public int UserID { get; private set; } = -1;
        public int PersonID { get; set; } = -1;
        public string UserName { get; set; } = "";
        public string PasswordHash { get; private set; } = "";
        public bool IsActive { get; set; } = true;
        public enPermissions Permissions { get; set; } = enPermissions.None;

        private clsPerson _person;
        public clsPerson Person => _person ?? (_person = clsPerson.Find(PersonID));

        public void SetPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword) || plainPassword.Length < 4)
                throw new clsBusinessException("Password must be at least 4 characters.");
            PasswordHash = clsUtil.HashPassword(plainPassword);
        }

        public bool CheckPassword(string plainPassword) =>
            string.Equals(PasswordHash, clsUtil.HashPassword(plainPassword), StringComparison.OrdinalIgnoreCase);

        public bool HasPermission(enPermissions p) =>
            Permissions == enPermissions.All || (Permissions & p) == p;

        public static DataTable GetAll() => clsUserData.GetAll();

        public static clsUser Find(int userID) => FromRow(clsUserData.GetByID(userID));
        public static clsUser FindByPersonID(int personID) => FromRow(clsUserData.GetByPersonID(personID));

        /// <summary>Returns the user if user name and password match, otherwise null.</summary>
        public static clsUser Login(string userName, string plainPassword) =>
            FromRow(clsUserData.GetByUserNameAndPassword((userName ?? "").Trim(), clsUtil.HashPassword(plainPassword)));

        private static clsUser FromRow(DataRow r)
        {
            if (r == null) return null;
            return new clsUser
            {
                Mode = enMode.Update,
                UserID = Convert.ToInt32(r["UserID"]),
                PersonID = Convert.ToInt32(r["PersonID"]),
                UserName = Convert.ToString(r["UserName"]).Trim(),
                PasswordHash = Convert.ToString(r["Password"]).Trim(),
                IsActive = Convert.ToBoolean(r["IsActive"]),
                Permissions = (enPermissions)Convert.ToInt32(r["Permissions"])
            };
        }

        public bool Save()
        {
            UserName = (UserName ?? "").Trim();
            if (PersonID <= 0) throw new clsBusinessException("Please select a person.");
            if (UserName.Length < 3) throw new clsBusinessException("User name must be at least 3 characters.");
            if (string.IsNullOrEmpty(PasswordHash)) throw new clsBusinessException("Password is required.");
            if (clsUserData.IsUserNameUsed(UserName, UserID)) throw new clsBusinessException($"User name '{UserName}' is already taken.");
            clsUser existing = FindByPersonID(PersonID);
            if (existing != null && existing.UserID != UserID) throw new clsBusinessException("This person is already a user.");

            _person = null;
            if (Mode == enMode.AddNew)
            {
                UserID = clsUserData.AddNew(PersonID, UserName, PasswordHash, IsActive, (int)Permissions);
                if (UserID == -1) return false;
                Mode = enMode.Update;
                return true;
            }
            return clsUserData.Update(UserID, PersonID, UserName, PasswordHash, IsActive, (int)Permissions);
        }

        public static bool Delete(int userID)
        {
            try { return clsUserData.Delete(userID); }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new clsBusinessException("This user has recorded transactions and cannot be deleted. Freeze the account (set it inactive) instead.");
            }
        }
    }
}
