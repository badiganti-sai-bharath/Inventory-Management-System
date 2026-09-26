namespace InventoryManagementSystem.Models
{
    public class AccountViewModel
    {
        // =====================================================
        // LOGIN MODEL
        // =====================================================

        public LoginViewModel Login { get; set; }
            = new LoginViewModel();


        // =====================================================
        // REGISTER MODEL
        // =====================================================

        public RegisterViewModel Register { get; set; }
            = new RegisterViewModel();
    }
}