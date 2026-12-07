using System.Data;
using static DVLDSystem_DataAccess.clsDBExecutor;

namespace DVLDSystem_DataAccess
{
    public static class clsCountryData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT CountryID, CountryName FROM Countries ORDER BY CountryName");

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM Countries WHERE CountryID = @ID", P("@ID", id));

        public static DataRow GetByName(string name) =>
            ExecuteRow("SELECT * FROM Countries WHERE CountryName = @Name", P("@Name", name));
    }

    public static class clsApplicationTypeData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT ApplicationTypeID AS ID, ApplicationTypeTitle AS Title, ApplicationFees AS Fees FROM ApplicationTypes ORDER BY ApplicationTypeID");

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM ApplicationTypes WHERE ApplicationTypeID = @ID", P("@ID", id));

        public static bool Update(int id, string title, decimal fees) =>
            ExecuteNonQuery("UPDATE ApplicationTypes SET ApplicationTypeTitle = @Title, ApplicationFees = @Fees WHERE ApplicationTypeID = @ID",
                P("@ID", id), P("@Title", title), P("@Fees", fees)) > 0;
    }

    public static class clsTestTypeData
    {
        public static DataTable GetAll() =>
            ExecuteQuery("SELECT TestTypeID AS ID, TestTypeTitle AS Title, TestTypeDescription AS Description, TestTypeFees AS Fees FROM TestTypes ORDER BY TestTypeID");

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM TestTypes WHERE TestTypeID = @ID", P("@ID", id));

        public static bool Update(int id, string title, string description, decimal fees) =>
            ExecuteNonQuery("UPDATE TestTypes SET TestTypeTitle = @Title, TestTypeDescription = @Desc, TestTypeFees = @Fees WHERE TestTypeID = @ID",
                P("@ID", id), P("@Title", title), P("@Desc", description), P("@Fees", fees)) > 0;
    }

    public static class clsLicenseClassData
    {
        public static DataTable GetAll() =>
            ExecuteQuery(@"SELECT LicenseClassID AS ID, ClassName, ClassDescription AS Description,
                                  MinimumAllowedAge AS MinAge, DefaultValidityLength AS ValidityYears, ClassFees AS Fees
                           FROM LicenseClasses ORDER BY LicenseClassID");

        public static DataRow GetByID(int id) =>
            ExecuteRow("SELECT * FROM LicenseClasses WHERE LicenseClassID = @ID", P("@ID", id));

        public static bool Update(int id, byte minAge, byte validity, decimal fees) =>
            ExecuteNonQuery(@"UPDATE LicenseClasses SET MinimumAllowedAge = @Age, DefaultValidityLength = @Validity, ClassFees = @Fees
                              WHERE LicenseClassID = @ID",
                P("@ID", id), P("@Age", minAge), P("@Validity", validity), P("@Fees", fees)) > 0;
    }

    public static class clsSettingsData
    {
        public static string Get(string key) =>
            ExecuteScalar("SELECT SettingValue FROM Settings WHERE SettingKey = @Key", P("@Key", key)) as string;

        public static void Set(string key, string value) =>
            ExecuteNonQuery(@"IF EXISTS (SELECT 1 FROM Settings WHERE SettingKey = @Key)
                                  UPDATE Settings SET SettingValue = @Value WHERE SettingKey = @Key
                              ELSE INSERT INTO Settings (SettingKey, SettingValue) VALUES (@Key, @Value)",
                P("@Key", key), P("@Value", value));
    }
}
