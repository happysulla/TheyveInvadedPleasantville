using System.Windows;
using System.Windows.Controls;
using MessageBox = System.Windows.MessageBox;
using PleasantvilleGame.Networking;

namespace PleasantvilleGame
{
   public partial class HostGameDialog : Window
   {
      public string SessionName { get; private set; } = "Pleasantville Session";
      public int Port { get; private set; } = MultiplayerSessionManager.DEFAULT_HOST_PORT;
      public string HostAddress { get; private set; } = "127.0.0.1";
      private bool myIsInitialized = false;

      public HostGameDialog()
      {
         InitializeComponent();
         myIsInitialized = true;
         HostAddressComboBox.ItemsSource = MultiplayerSessionManager.GetAdvertisedHostAddresses();
         HostAddressComboBox.SelectedIndex = 0;
         UpdateClientAddressPreview();
      }

      private void Ok_Click(object sender, RoutedEventArgs e)
      {
         string sessionName = SessionNameTextBox.Text.Trim();
         if (string.IsNullOrWhiteSpace(sessionName))
         {
            MessageBox.Show(this, "Enter a session name.", "Host Game", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
         }

         if (!int.TryParse(PortTextBox.Text.Trim(), out int port) || port < 1024 || port > 65535)
         {
            MessageBox.Show(this, "Enter a valid TCP port between 1024 and 65535.", "Host Game", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
         }

         string? hostAddress = HostAddressComboBox.SelectedItem as string;
         if (string.IsNullOrWhiteSpace(hostAddress))
         {
            MessageBox.Show(this, "Select the host IP address to share with the Town player.", "Host Game", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
         }

         SessionName = sessionName;
         Port = port;
         HostAddress = hostAddress;
         DialogResult = true;
      }

      private void HostAddressComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         UpdateClientAddressPreview();
      }

      private void PortTextBox_TextChanged(object sender, TextChangedEventArgs e)
      {
         UpdateClientAddressPreview();
      }

      private void UpdateClientAddressPreview()
      {
         if (false == myIsInitialized)
            return;
         string hostAddress = HostAddressComboBox.SelectedItem as string ?? "127.0.0.1";
         int port = MultiplayerSessionManager.DEFAULT_HOST_PORT;
         if (int.TryParse(PortTextBox.Text.Trim(), out int parsedPort) && parsedPort >= 1 && parsedPort <= 65535)
         {
            port = parsedPort;
         }
         ClientAddressTextBox.Text = MultiplayerSessionManager.BuildServerAddress(hostAddress, port);
      }
   }
}
