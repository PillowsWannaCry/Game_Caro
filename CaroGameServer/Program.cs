using System;
using System.Threading;
using System.Windows.Forms;

namespace CaroGameServer
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Server caroServer = new Server();
            ServerForm serverManagementForm = null;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            serverManagementForm = new ServerForm(caroServer);

            caroServer.SetManagementForm(serverManagementForm);

            Thread serverThread = new Thread(() =>
            {
                caroServer.StartServer(CaroGameLibrary.Constant.Cons.SERVER_PORT);
            });
            serverThread.IsBackground = true;
            serverThread.Start();

            Application.Run(serverManagementForm);
        }
    }
}