#region imports

using Android.Database.Sqlite;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using Android.Window;
using Android.OS;
using System.IO;
using Path = System.IO.Path;
using ColorStateList = Android.Content.Res.ColorStateList;
using ContentValues = Android.Content.ContentValues;
using Android.Drm;
using System.Text.RegularExpressions;
using System.Runtime.Intrinsics.Arm;
#endregion

namespace ServiceLogger
{
    [Activity(Label = "@string/app_name", MainLauncher = true)]
    public class MainActivity : Activity
    {

        #region variable declaration

        // screen enum
        private enum Screen
        {
            Home,
            Ordre,
            Settings,
            Customers,
            NewOrdre,
            NewCustomer,
            InspectCustomer,
            InspectOrder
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

        #endregion

        #region init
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
Id TEXT PRIMARY KEY NOT NULL,
Name TEXT NOT NULL,
PhoneNr TEXT,
Email TEXT,
Adress TEXT,
Info TEXT,
Revision INTEGER NOT NULL DEFAULT 0,
LastModified INTEGER NOT NULL,
IsDeleted INTEGER NOT NULL DEFAULT 0,
IsArchived INTEGER NOT NULL DEFAULT 0
)
");
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Orders(
Id TEXT PRIMARY KEY NOT NULL,
OrderNumber INTEGER UNIQUE,
Revision INTEGER NOT NULL DEFAULT 0,
LastModified INTEGER NOT NULL,
IsDeleted INTEGER NOT NULL DEFAULT 0,
IsArchived INTEGER NOT NULL DEFAULT 0,
CustomerId TEXT NOT NULL,
Summary TEXT,
Timestamp INTEGER NOT NULL,
FOREIGN KEY (CustomerId) REFERENCES Customers(Id)
)
");
            db!.ExecSQL(@"
CREATE TABLE IF NOT EXISTS Files(
Id TEXT PRIMARY KEY NOT NULL,
OrderId TEXT NOT NULL,
FilePath TEXT NOT NULL,
Revision INTEGER NOT NULL DEFAULT 0,
LastModified INTEGER NOT NULL,
IsDeleted INTEGER NOT NULL DEFAULT 0,
IsArchived INTEGER NOT NULL DEFAULT 0,
FOREIGN KEY (OrderId) REFERENCES Orders(Id)
)
");

            //start at main
            showMainMenu();

        }
        #endregion


        #region helpers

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

        private void Vibrate(int duration,int amplitude)
        {
            VibratorManager manager = (VibratorManager)GetSystemService(VibratorManagerService)!;

            manager.DefaultVibrator.Vibrate(
                VibrationEffect.CreateOneShot(duration, amplitude)
                );
        }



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
                    specialButton.Click += (s, e) => {
                    showNewOrderScreen();
                    };

                    break;
                case Screen.Customers:
                    title.Text = "Kunder";
                    specialButton = new ImageButton(this);
                    specialButton.SetImageResource(Resource.Drawable.plus);
                    specialButton.SetBackgroundColor(Color.Transparent);
                    specialButton.SetColorFilter(Color.White);
                    specialButton.Click += (s,e) => {
                    showNewCustomerScreen();
                    };

                    break;
                case Screen.Settings: title.Text = "Instillinger"; break;
                case Screen.NewCustomer: title.Text = "Registrer ny kunde"; break;
                case Screen.InspectCustomer: title.Text = "Kunde Profil"; break;
                case Screen.NewOrdre: title.Text = "Ny Ordre";break;

                default: title.Text="???????"; break;
            }

            layout.AddView(title);


            if(specialButton is not null)
            {
                View spacer = new View(this);

                spacer.LayoutParameters = new LinearLayout.LayoutParams(0, 0, 1f);

                layout.AddView(spacer);

                specialButton.LayoutParameters = new LinearLayout.LayoutParams(Dp(46), Dp(36));
                specialButton.SetPadding(Dp(5), Dp(5), Dp(10), Dp(5));
                specialButton.SetScaleType(ImageView.ScaleType.FitCenter);                                                                                                                                          
                layout.AddView(specialButton);
            }


            layout.SetGravity(GravityFlags.CenterVertical);
            layout.SetPadding(0, Dp(12), 0, Dp(12));

            return layout;
        }


        /// <summary>
        /// Makes an input field section
        /// </summary>
        /// <param name="hint">The hint for the text box</param>
        /// <param name="name">The label above the text box</param>
        /// <param name="hintColor">Color of the hint text</param>
        /// <returns>Returns a linear layout containing the field and a refrence to the input field</returns>
        private (LinearLayout, EditText) MakeInputField(string hint, string name, Color hintColor)
        {

            GradientDrawable background = new GradientDrawable();
            background.SetColor(Color.DarkGray);
            background.SetCornerRadius(Dp(4));

            LinearLayout.LayoutParams parameters = new LinearLayout.LayoutParams(-1, -2);
            parameters.SetMargins(0, 0, 0, Dp(12));


            EditText input = new EditText(this);
            input.Hint = hint;
            input.TextSize = 20;
            input.SetTextColor(Color.White);
            input.SetHintTextColor(hintColor);
            input.LayoutParameters = parameters;
            input.Background = background;
            input.SetPadding(Dp(4), Dp(4), Dp(4), Dp(4));


            LinearLayout layout = new LinearLayout(this);
            layout.SetPadding(Dp(5), Dp(8), Dp(5), Dp(8));
            layout.Orientation = Orientation.Vertical;


            TextView text = new TextView(this);
            text.Text = name;
            text.TextSize = 20;
            text.SetTextColor(Color.White);
            text.LayoutParameters = parameters;

            layout.AddView(text);
            layout.AddView(input);

            layout.SetBackgroundColor(Color.Transparent);

            return (layout, input);
        }


        /// <summary>
        /// Makes a linear layout to act as a button in the customer (or any) list
        /// Terrible naming Ik, sorry future me
        /// </summary>
        /// <param name="name">The name of the customer</param>
        /// <param name="even">true/false if the entry is an even number in the list for zebra striping</param>
        /// <param name="timestamp">Unix timestamp in ms</param>
        /// <returns>returns a linear layout</returns>
        LinearLayout MakeLinearlayoutListButton(string name,long timestamp, bool even = false)
        {
            LinearLayout layout = new LinearLayout(this);
            
            layout.Orientation = Orientation.Horizontal;
            layout.SetBackgroundColor(even?Color.ParseColor("#8F151B2B") :Color.Transparent);
            layout.Clickable = true;


            TextView timestampView = new TextView(this);
            timestampView.Text = DateTimeOffset.FromUnixTimeMilliseconds(timestamp).ToLocalTime().ToString("dd.MM.yy");
            layout.AddView(timestampView);

            Space spacer = new Space(this);
            spacer.LayoutParameters = new LinearLayout.LayoutParams(0, 0, 1f);
            layout.AddView(spacer);

            
            TextView nameView = new TextView(this);
            nameView.Text = name;
            nameView.Gravity = GravityFlags.Right;
            nameView.SetTextColor(Color.White);
            layout.AddView(nameView);

            layout.SetPadding(Dp(3),Dp(6),Dp(3),Dp(6));

            return layout;
        }

        /// <summary>
        /// Clears and populates a container with a customer list according to an optional search term
        /// </summary>
        /// <param name="container">The container to populate, a LinearLayout</param>
        /// <param name="searchTerm">Optional, the search term</param>
        private void makeCustomerListToContainer(LinearLayout container,string searchTerm = "")
        {
            //clear container
            container.RemoveAllViews();

            //fetch customers from db
            using var cursor = db!.RawQuery("SELECT * FROM Customers WHERE IsDeleted = 0 AND Name LIKE ?", new string[] {$"%{searchTerm}%"});

            //iterate trough all profiles adding them to the list
            while (cursor.MoveToNext())
            {

                string id = cursor.GetString(cursor.GetColumnIndexOrThrow("Id"))!;
                string name = cursor.GetString(cursor.GetColumnIndexOrThrow("Name"))!;
                long timestamp = cursor.GetLong(cursor.GetColumnIndexOrThrow("LastModified"));

                LinearLayout button = MakeLinearlayoutListButton(name, timestamp, cursor.Position % 2 == 0);
                button.Click += (s, e) =>
                {
                    showInspectCustomerScreen(id);
                };

                container.AddView(button);

            }
        }

        #endregion


        #region screens

        private void showMainMenu()
        {
            //Set current page
            CurrentScreen = Screen.Home;

            //base layout
            LinearLayout mainMenu = MakeBaseLayout();

            //Ordre button
            Button ordre = new Button(this);
            ordre.SetPadding(0, Dp(5), 0, Dp(5));
            ordre.Text = "ORDRE";

            //ordre button event listener
            ordre.Click += (s, e) =>
            {
                showOrdreScreen();
            };

            //Kunder Button
            Button kunder = new Button(this);
            kunder.SetPadding(0,Dp(5),0,Dp(5));
            kunder.Text = "KUNDER";

            //kunder bytton event listener
            kunder.Click += (s, e) => {
                showCustomersScreen();
            };


            // Add buttons and such to layout
            mainMenu.AddView(ordre);
            mainMenu.AddView(kunder);


            // Set main menu as the screen
            SetContentView(mainMenu);

        }


        /// <summary>
        /// Switches the screen to the ordre overview
        /// </summary>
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

        /// <summary>
        /// Switches the screen to the customers overview
        /// </summary>
        private void showCustomersScreen()
        {
            //set current page
            CurrentScreen = Screen.Customers;

            //make scrollview and container
            ScrollView scroll = new ScrollView(this);
            LinearLayout scrollContainer = new LinearLayout(this);
            scrollContainer.SetBackgroundColor(Color.Transparent);
            scrollContainer.Orientation = Orientation.Vertical;
            LinearLayout innerScrollContainer = new LinearLayout(this);
            innerScrollContainer.SetBackgroundColor(Color.Transparent);
            innerScrollContainer.Orientation = Orientation.Vertical;
            scroll.AddView(scrollContainer);

            //base layout
            LinearLayout customerLayout = MakeBaseLayout();
            customerLayout.AddView(scroll);

            //search bar
            EditText searchBar = new EditText(this);
            searchBar.Hint = "Søk";
            searchBar.SetTextColor(Color.White);
            searchBar.SetSingleLine(true);
            searchBar.SetPadding(Dp(5), Dp(5), Dp(5), Dp(12));
            searchBar.TextChanged += (s, e) => {
                if (string.IsNullOrWhiteSpace(searchBar.Text)) {makeCustomerListToContainer(innerScrollContainer); return; }
                makeCustomerListToContainer(innerScrollContainer, searchBar.Text.Trim());
            };

            scrollContainer.AddView(searchBar);

            scrollContainer.AddView(innerScrollContainer);

            makeCustomerListToContainer(innerScrollContainer);

            // Set customers layout as the screen
            SetContentView(customerLayout);

        }

        private void showInspectCustomerScreen(string customerId)
        {
            using var cursor = db!.RawQuery("SELECT * FROM Customers WHERE Id = ?", new string[] { customerId });


            string? name;
            string? phoneNr;
            string? Email;
            string? Adress;
            string? Info;
            long? lastModified;


            if (cursor.MoveToFirst()) {
                name = cursor.GetString(cursor.GetColumnIndexOrThrow("Name"));
                phoneNr = cursor.GetString(cursor.GetColumnIndexOrThrow("PhoneNr"));
                Email = cursor.GetString(cursor.GetColumnIndexOrThrow("Email"));
                Adress = cursor.GetString(cursor.GetColumnIndexOrThrow("Adress"));
                Info = cursor.GetString(cursor.GetColumnIndexOrThrow("Info"));
                lastModified = cursor.GetLong(cursor.GetColumnIndexOrThrow("LastModified"));
            } else
            {
                Vibrate(120, -1);
                return;
            }

            CurrentScreen = Screen.InspectCustomer;

            LinearLayout layout = MakeBaseLayout();

            //make scroll stuff
            ScrollView scroll = new ScrollView(this);
            LinearLayout scrollcontainer = new LinearLayout(this);
            scrollcontainer.SetBackgroundColor(Color.Transparent);
            scroll.AddView(scrollcontainer);
            layout.AddView(scroll);
            scrollcontainer.Orientation = Orientation.Vertical;

            TextView nameLabel = new TextView(this);
            nameLabel.SetTextColor(Color.White);
            nameLabel.TextSize = 35;
            nameLabel.Text = name ?? "Noe har gått alvorlig galt her";
            nameLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            TextView phoneLabel = new TextView(this);
            phoneLabel.SetTextColor(Color.White);
            phoneLabel.TextSize = 20;
            phoneLabel.Text = "Telefon nummer: "+(string.IsNullOrWhiteSpace(phoneNr)?"N/A":phoneNr);
            phoneLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            TextView emalLabel = new TextView(this);
            emalLabel.SetTextColor(Color.White);
            emalLabel.TextSize = 20;
            emalLabel.Text = "E-post: "+(string.IsNullOrWhiteSpace(Email)?"N/A":Email);
            emalLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            TextView adressLabel = new TextView(this);
            adressLabel.SetTextColor(Color.White);
            adressLabel.TextSize = 20;
            adressLabel.Text = "Adresse: "+(string.IsNullOrWhiteSpace(Adress)?"N/A":Adress);
            adressLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            TextView infoLabel = new TextView(this);
            infoLabel.SetTextColor(Color.White);
            infoLabel.TextSize = 20;
            infoLabel.Text ="Diverse Info: "+(string.IsNullOrWhiteSpace(Info)?"N/A":Info);
            infoLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            TextView timestampLabel = new TextView(this);
            timestampLabel.SetTextColor(Color.White);
            timestampLabel.TextSize = 18;
            timestampLabel.Text = "Sist forandret: "+(lastModified is not null ? DateTimeOffset.FromUnixTimeMilliseconds(lastModified.Value).ToLocalTime().ToString("dd.MM.yy") : "Noe har gått relativt galt her");
            timestampLabel.SetPadding(Dp(5), Dp(5), Dp(5), Dp(5));

            scrollcontainer.AddView(nameLabel);
            scrollcontainer.AddView(phoneLabel);
            scrollcontainer.AddView(emalLabel);
            scrollcontainer.AddView(adressLabel);
            scrollcontainer.AddView(infoLabel);
            scrollcontainer.AddView(timestampLabel);

            SetContentView(layout);
        }


        /// <summary>
        /// Show form to register a new customer
        /// </summary>
        private void showNewCustomerScreen()
        {
            // set the current page
            CurrentScreen = Screen.NewCustomer;

            //Make scroll Container
            ScrollView scrollView = new ScrollView(this);
            LinearLayout scrollContainer = new LinearLayout(this);
            scrollContainer.Orientation = Orientation.Vertical;
            scrollContainer.SetBackgroundColor(Color.Transparent);
            scrollView.AddView(scrollContainer);

            //make base layout
            LinearLayout makeCustomerLayout = MakeBaseLayout();

            makeCustomerLayout.AddView(scrollView);


            // === Make Inputs ====

            (LinearLayout nameInput, EditText nameInputField) = MakeInputField("Påkrevd", "Navn",Color.ParseColor("#BD4646"));
            (LinearLayout phoneNumberInput, EditText phoneNumberInputField) = MakeInputField("Valgfri", "Telfon", Color.Gray);
            (LinearLayout eMailAdressInput, EditText eMailAdressInputField) = MakeInputField("Valgfri", "E-post", Color.Gray);
            (LinearLayout adressInput, EditText adressInputField) = MakeInputField("Valgfri", "Adresse", Color.Gray);
            (LinearLayout miscInfoInput, EditText miscInfoInputField) = MakeInputField("Valgfri", "Info", Color.Gray);


            //Add inputs to the view
            scrollContainer.AddView(nameInput);
            scrollContainer.AddView(phoneNumberInput);
            scrollContainer.AddView(eMailAdressInput);
            scrollContainer.AddView(adressInput);
            scrollContainer.AddView(miscInfoInput);

            //Submit button
            Button submitButton = new Button(this);
            submitButton.Text = "Lagre";
            submitButton.BackgroundTintList = ColorStateList.ValueOf(Color.LightGreen);
            submitButton.LayoutParameters = new LinearLayout.LayoutParams(-1, -2) { LeftMargin = Dp(10),RightMargin = Dp(10) };

            submitButton.Click += (s, e) =>
            {
                //Validate input
                if (string.IsNullOrEmpty(nameInputField.Text?.Trim()))
                {
                    nameInputField.Error = "Navn er påkrevd";
                    nameInputField.RequestFocus();
                    Vibrate(120, -1);
                    return;
                }

                // name
                string name = Regex.Replace(nameInputField.Text, @"\s+", " ").Trim();

                //all other shit that may be null
                string? phoneNumber = phoneNumberInputField.Text?.Trim();
                string? eMail = eMailAdressInputField.Text?.Trim();
                string? adress = adressInputField.Text?.Trim();
                string? misc = miscInfoInputField.Text?.Trim();

                ContentValues values = new ContentValues();
                values.Put("Id",Guid.NewGuid().ToString());
                values.Put("Name",name);
                values.Put("PhoneNr", phoneNumber);
                values.Put("Email", eMail);
                values.Put("Adress", adress);
                values.Put("Info", misc);
                values.Put("Revision", 0);
                values.Put("LastModified",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

                long result = db!.Insert("Customers", null, values);

                if(result == -1)
                {
                    Vibrate(250, 255);
                }
                else
                {
                    showCustomersScreen();
                }


            };



            scrollContainer.AddView(submitButton);

            //set the view
            SetContentView (makeCustomerLayout);

        }

        private void showNewOrderScreen()
        {
            //set the current page
            CurrentScreen = Screen.NewOrdre;

            LinearLayout layout = MakeBaseLayout();
        }

        #endregion


        #region back button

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
                            Toast.MakeText(main,"Dobbeltrykk for å lukke",ToastLength.Short)?.Show();
                        }
                        break;
                    case Screen.Customers:
                    case Screen.Ordre:
                        main.showMainMenu();
                        break;
                    case Screen.InspectCustomer:
                    case Screen.NewCustomer:
                        main.showCustomersScreen();
                        break;
                    case Screen.NewOrdre:
                        main.showOrdreScreen();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion



    }
}