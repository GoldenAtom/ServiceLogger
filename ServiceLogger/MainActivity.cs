using Android.Database.Sqlite;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Android.Window;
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
        string topBarBackgroundColor = "#FFDD00";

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
");
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Orders(
Id INTEGER PRIMARY KEY,
CustomerId INTEGER NOT NULL,
Summary TEXT,
Timestamp INTEGER NOT NULL,
FOREIGN KEY (CustomerId) REFERENCES Customers(Id)
)
");
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Files(
Id INTEGER PRIMARY KEY,
OrderId INTEGER NOT NULL,
FilePath TEXT NOT NULL,
FOREIGN KEY (OrderId) REFERENCES Orders(Id)
)
");

            //start at main
            showMainMenu();

        }


        // ======== Math helpers n' such ===========

        /// <summary>
        /// Converts DP to actual pixels
        /// </summary>
        /// <param name="value">DP count</param>
        /// <returns></returns>
        private int Dp(float value)
        {
            return (int)Math.Round(value * Resources!.DisplayMetrics!.Density);
        }

        // =========================================


        /// <summary>
        /// Makes the background base layout. its mostly there to keep most of the layout definitions in one spot to easily make changes
        /// </summary>
        /// <param name="includeTopBar">Wether to generate the top bar for the page or not</param>
        /// <returns>Returns a linear layout</returns>
        LinearLayout MakeBaseLayout(bool includeTopBar = true) // make the bacground linear layout
        {
            LinearLayout layout = new LinearLayout(this);

            layout.Orientation = Orientation.Vertical;
            layout.SetBackgroundColor(Color.ParseColor(defaultBackgroundColor));

            if (includeTopBar)
            {
                layout.AddView(MakeTopBar(CurrentScreen));
            }

            return layout;
        }


        /// <summary>
        /// Makes the top navigation bar
        /// </summary>
        /// <param name="screen">The screen the top bar belongs to for title and button placement</param>
        /// <returns>Returns a horizontal linear layout</returns>
        LinearLayout MakeTopBar(Screen screen) // make top bar for navigation and such
        {
            LinearLayout layout = new LinearLayout(this);

            layout.Orientation=Orientation.Horizontal;
            layout.SetBackgroundColor(Color.ParseColor(topBarBackgroundColor));


            TextView title = new TextView(this);

            title.TextSize = 20;
            title.SetTextColor(Color.White);
            title.SetPadding(Dp(10), 0, Dp(10), 0);

            ImageButton? specialButton = null;

            switch (screen){
                case Screen.Home: title.Text = "Hovedmeny"; break;

                case Screen.Ordre: 
                    title.Text = "Ordre";
                    specialButton = new ImageButton(this);
                    specialButton.SetImageResource(Resource.Drawable.plus);
                    specialButton.SetBackgroundColor(Color.Transparent);
                    specialButton.SetColorFilter(Color.White);

                    break;
                case Screen.Settings: title.Text = "Instillinger"; break;

                default: title.Text="???????"; break;
            }

            layout.AddView(title);


            if(specialButton is not null)
            {
                View spacer = new View(this);

                spacer.LayoutParameters = new LinearLayout.LayoutParams(0, 0, 1f);

                layout.AddView(spacer);

                specialButton.LayoutParameters = new LinearLayout.LayoutParams(Dp(48), Dp(48));
                specialButton.SetPadding(Dp(10), Dp(10), Dp(10), Dp(10));
                specialButton.SetScaleType(ImageView.ScaleType.FitCenter);                                                                                                                                          
                layout.AddView(specialButton);
            }



            layout.SetPadding(0, Dp(12), 0, Dp(12));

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