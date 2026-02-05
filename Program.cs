using System;
using System.ServiceProcess;

static class Program
{
    static void Main()
    {
        if (Environment.UserInteractive)
        {
            // Run as console for testing
            var service = new FolderBackupWorker();
            service.StartConsole();
            Console.WriteLine("Press Enter to stop...");
            Console.ReadLine();
            service.Stop();
        }
        else
        {
            // Run as Windows Service
            ServiceBase.Run(new FolderBackupWorker());
        }
    }
}
