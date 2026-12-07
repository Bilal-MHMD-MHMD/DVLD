using System;
using System.Data;
using static DVLDSystem_DataAccess.clsDBExecutor;

namespace DVLDSystem_DataAccess
{
    public static class clsPersonData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM People_View ORDER BY PersonID");

        public static DataRow GetByID(int personID) =>
            ExecuteRow("SELECT * FROM People WHERE PersonID = @ID", P("@ID", personID));

        public static DataRow GetByNationalNo(string nationalNo) =>
            ExecuteRow("SELECT * FROM People WHERE NationalNo = @No", P("@No", nationalNo));

        public static bool IsNationalNoUsed(string nationalNo, int exceptPersonID) =>
            Exists("SELECT 1 FROM People WHERE NationalNo = @No AND PersonID <> @ID",
                P("@No", nationalNo), P("@ID", exceptPersonID));

        public static int AddNew(string nationalNo, string first, string second, string third, string last,
            DateTime dateOfBirth, byte gender, string address, string phone, string email, int countryID, string imagePath) =>
            Insert(@"INSERT INTO People (NationalNo, FirstName, SecondName, ThirdName, LastName, DateOfBirth, Gender,
                                         Address, Phone, Email, NationalityCountryID, ImagePath)
                     VALUES (@No, @First, @Second, @Third, @Last, @DOB, @Gender, @Address, @Phone, @Email, @Country, @Image)",
                P("@No", nationalNo), P("@First", first), P("@Second", second), P("@Third", third), P("@Last", last),
                P("@DOB", dateOfBirth), P("@Gender", gender), P("@Address", address), P("@Phone", phone),
                P("@Email", email), P("@Country", countryID), P("@Image", imagePath));

        public static bool Update(int personID, string nationalNo, string first, string second, string third, string last,
            DateTime dateOfBirth, byte gender, string address, string phone, string email, int countryID, string imagePath) =>
            ExecuteNonQuery(@"UPDATE People SET NationalNo = @No, FirstName = @First, SecondName = @Second, ThirdName = @Third,
                                     LastName = @Last, DateOfBirth = @DOB, Gender = @Gender, Address = @Address, Phone = @Phone,
                                     Email = @Email, NationalityCountryID = @Country, ImagePath = @Image
                              WHERE PersonID = @ID",
                P("@ID", personID), P("@No", nationalNo), P("@First", first), P("@Second", second), P("@Third", third),
                P("@Last", last), P("@DOB", dateOfBirth), P("@Gender", gender), P("@Address", address), P("@Phone", phone),
                P("@Email", email), P("@Country", countryID), P("@Image", imagePath)) > 0;

        public static bool Delete(int personID) =>
            ExecuteNonQuery("DELETE FROM People WHERE PersonID = @ID", P("@ID", personID)) > 0;
    }

    public static class clsUserData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT * FROM Users_View ORDER BY UserID");

        public static DataRow GetByID(int userID) =>
            ExecuteRow("SELECT * FROM Users WHERE UserID = @ID", P("@ID", userID));

        public static DataRow GetByPersonID(int personID) =>
            ExecuteRow("SELECT * FROM Users WHERE PersonID = @ID", P("@ID", personID));

        public static DataRow GetByUserNameAndPassword(string userName, string passwordHash) =>
            ExecuteRow("SELECT * FROM Users WHERE UserName = @UserName AND Password = @Password",
                P("@UserName", userName), P("@Password", passwordHash));

        public static bool IsUserNameUsed(string userName, int exceptUserID) =>
            Exists("SELECT 1 FROM Users WHERE UserName = @UserName AND UserID <> @ID",
                P("@UserName", userName), P("@ID", exceptUserID));

        public static int AddNew(int personID, string userName, string passwordHash, bool isActive, int permissions) =>
            Insert("INSERT INTO Users (PersonID, UserName, Password, IsActive, Permissions) VALUES (@PersonID, @UserName, @Password, @Active, @Perm)",
                P("@PersonID", personID), P("@UserName", userName), P("@Password", passwordHash), P("@Active", isActive), P("@Perm", permissions));

        public static bool Update(int userID, int personID, string userName, string passwordHash, bool isActive, int permissions) =>
            ExecuteNonQuery(@"UPDATE Users SET PersonID = @PersonID, UserName = @UserName, Password = @Password,
                                     IsActive = @Active, Permissions = @Perm WHERE UserID = @ID",
                P("@ID", userID), P("@PersonID", personID), P("@UserName", userName), P("@Password", passwordHash),
                P("@Active", isActive), P("@Perm", permissions)) > 0;

        public static bool Delete(int userID) =>
            ExecuteNonQuery("DELETE FROM Users WHERE UserID = @ID", P("@ID", userID)) > 0;
    }
}
