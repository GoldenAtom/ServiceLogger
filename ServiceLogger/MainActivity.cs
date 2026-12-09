using Android.Widget;
using Android.Graphics;
using Android.Window;
using Android.Database.Sqlite;
using System.IO;
using Path = System.IO.Path;

namespace ServiceLogger
{
    [Activity(Label = "@string/app_name", MainLauncher = true)]
    public class MainActivity : Activity
    {

        // screen enum
        private enum Screen
        {
            Home,
            Ordre,
            Settings
        }


        // back button stuff
            private Screen CurrentScreen = Screen.Home; // keep track of where we are so we know where we was
            private long lastBackPress = 0; // to compare for double press
            private int doubleTapWindow = 500; // how quicklu to tap for doouble press

        /// Default Colors
        string defaultBackgroundColor = "#4E4E5C";

        //SQLite
        private SQLiteDatabase? db;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            ActionBar?.Hide();

            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(
                    IOnBackInvokedDispatcher.PriorityDefault,
                    new BackCallback(this)
                );
            }


            //make or open local database
            string path = Path.Combine(FilesDir!.AbsolutePath, "ServiceLogger.db");

            db = SQLiteDatabase.OpenOrCreateDatabase(path, null)!;

            db.SetForeignKeyConstraintsEnabled(true);

            //make sqlite tables
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Customers(
Id INTEGER PRIMARY KEY,
Name TEXT NOT NULL,
PhoneNr TEXT,
Email TEXT,
Adress TEXT,
Info TEXT
)
")
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Orders(
Id INTEGER PRIMARY KEY,
CustomerId INTEGER NOT NULL,
Summary TEXT,
Timestamp INTEGER NOT NULL,
FOREIGN KEY (CustomerId) REFRENCES Customers(Id)
)
")
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Files(
Id INTEGER PRIMARY KEY,
OrderId INTEGER NOT NULL,
FilePath TEXT NOT NULL,
FOREIGN KEY (OrderId) REFRENCES Orders(Id)
)
")

            //start at main
            showMainMenu();

        }

        LinearLayout MakeBaseLayout()
        {
            LinearLayout layout = new LinearLayout(this);

            layout.Orientation = Orientation.Vertical;
            layout.SetBackgroundColor(Color.ParseColor(defaultBackgroundColor));

            return layout;
        }


        private void showMainMenu()
        {
            //Set current page
            CurrentScreen = Screen.Home;

            //base layout
            LinearLayout mainMenu = MakeBaseLayout();

            //Ordre button
            Button ordre = new Button(this);
            ordre.Text = "ORDRE";

            //ordre button event listener
            ordre.Click += (s, e) =>
            {
                showOrdreScreen();
            };


            // Add buttons and such to layout
            mainMenu.AddView(ordre);


            // Set main menu as the screen
            SetContentView(mainMenu);

        }

        private void showOrdreScreen()
        {

            //Set current page
            CurrentScreen = Screen.Ordre;

            //base layout
            LinearLayout ordreLayout = MakeBaseLayout();



            // Add buttons and such to layout


            // Set ordre layout as the screen
            SetContentView(ordreLayout);
        }

        private class BackCallback : Java.Lang.Object, IOnBackInvokedCallback
        {

            private MainActivity main;

            public BackCallback(MainActivity activity)
            {
                main = activity;
            }

            public void OnBackInvoked() // hopefully I know where to take em
            {
                long now = Android.OS.SystemClock.ElapsedRealtime();
                switch (main.CurrentScreen)
                {
                    case Screen.Home:
                        if(now-main.lastBackPress < main.doubleTapWindow) // double tapped
                        {
                            main.Finish();
                        } else // didnt doulbe tap
                        {
                            main.lastBackPress = now;
                            Toast.MakeText(main,"Press again to exit",ToastLength.Short)?.Show();
                        }
                        break;
                    case Screen.Ordre:
                        main.showMainMenu();
                        break;
                    default:
                        break;
                }
            }
        }

    }
}