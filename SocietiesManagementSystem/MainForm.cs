using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SocietiesManagementSystem.Infrastructure;

namespace SocietiesManagementSystem
{
    public sealed class MainForm : Form
    {
        private readonly Panel _root = new Panel();
        private Panel _content;
        private Session _session;

        // Main container form; all role dashboards are rendered inside this shell.
        public MainForm()
        {
            Text = "Societies Management System";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1100, 720);
            Font = new Font("Segoe UI", 10F);

            _root.Dock = DockStyle.Fill;
            Controls.Add(_root);

            ShowLogin();
        }

        // Displays login controls and routes authenticated users to role dashboards.
        private void ShowLogin()
        {
            _session = null;
            _root.Controls.Clear();

            var wrapper = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(246, 248, 251),
                ColumnCount = 3,
                RowCount = 3
            };
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 430));
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            wrapper.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            wrapper.RowStyles.Add(new RowStyle(SizeType.Absolute, 360));
            wrapper.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            _root.Controls.Add(wrapper);

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(28)
            };
            wrapper.Controls.Add(card, 1, 1);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 10
            };
            card.Controls.Add(layout);

            layout.Controls.Add(new Label
            {
                Text = "Societies Management System",
                Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            });
            layout.Controls.Add(new Label
            {
                Text = "Centralized desktop portal for students, societies, and administration.",
                ForeColor = Color.FromArgb(85, 91, 101),
                Dock = DockStyle.Fill
            });

            var email = new TextBox { Dock = DockStyle.Fill };
            var password = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Fill };
            var message = new Label { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
            var login = PrimaryButton("Log in");
            var register = SecondaryButton("Create student account");

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(new Label { Text = "Email", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft });
            layout.Controls.Add(email);
            layout.Controls.Add(new Label { Text = "Password", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft });
            layout.Controls.Add(password);
            layout.Controls.Add(message);
            layout.Controls.Add(login);
            layout.Controls.Add(register);

            login.Click += delegate
            {
                try
                {
                    Database.EnsureDefaultAdmin();
                    var user = Database.Query(
                        @"SELECT TOP 1 UserId, FullName, Email, Role
                          FROM Users
                          WHERE Email=@Email AND PasswordHash=@PasswordHash AND Status='Active'",
                        new SqlParameter("@Email", email.Text.Trim()),
                        new SqlParameter("@PasswordHash", Crypto.HashPassword(password.Text)));

                    if (user.Rows.Count == 0)
                    {
                        message.Text = "Invalid credentials or suspended account.";
                        return;
                    }

                    _session = new Session
                    {
                        UserId = Convert.ToInt32(user.Rows[0]["UserId"]),
                        FullName = user.Rows[0]["FullName"].ToString(),
                        Email = user.Rows[0]["Email"].ToString(),
                        Role = user.Rows[0]["Role"].ToString()
                    };

                    Database.Log(_session.UserId, "Login", _session.Email + " logged in.");
                    ShowDashboard();
                }
                catch (Exception ex)
                {
                    message.Text = "Database error. Run database/schema.sql first. " + ex.Message;
                }
            };

            register.Click += delegate { RegisterStudent(); };
        }

        // Creates a student account and stores the linked academic profile.
        private void RegisterStudent()
        {
            using (var dialog = new InputDialog(
                "Create student account",
                new InputDialog.Field("name", "Full name"),
                new InputDialog.Field("email", "Email"),
                new InputDialog.Field("password", "Password", "", InputDialog.FieldKind.Password),
                new InputDialog.Field("registration", "Registration no."),
                new InputDialog.Field("department", "Department"),
                new InputDialog.Field("semester", "Semester")))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                var values = dialog.Values;
                try
                {
                    var userId = Convert.ToInt32(Database.Scalar(
                        @"INSERT INTO Users(FullName, Email, PasswordHash, Role, Status)
                          OUTPUT INSERTED.UserId
                          VALUES(@FullName, @Email, @PasswordHash, 'Student', 'Active')",
                        new SqlParameter("@FullName", values["name"]),
                        new SqlParameter("@Email", values["email"].Trim()),
                        new SqlParameter("@PasswordHash", Crypto.HashPassword(values["password"]))));

                    Database.Execute(
                        @"INSERT INTO Students(StudentId, RegistrationNo, Department, Semester)
                          VALUES(@StudentId, @RegistrationNo, @Department, @Semester)",
                        new SqlParameter("@StudentId", userId),
                        new SqlParameter("@RegistrationNo", values["registration"]),
                        new SqlParameter("@Department", values["department"]),
                        new SqlParameter("@Semester", ToInt(values["semester"], 1)));

                    Database.Log(userId, "StudentRegistered", values["email"] + " created an account.");
                    Info("Student account created. You can log in now.");
                }
                catch (Exception ex)
                {
                    Error("Could not create account: " + ex.Message);
                }
            }
        }

        // Builds role-specific navigation after a successful login.
        private void ShowDashboard()
        {
            _root.Controls.Clear();

            var shell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _root.Controls.Add(shell);

            var nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(31, 41, 55),
                Padding = new Padding(14)
            };
            shell.Controls.Add(nav, 0, 0);

            nav.Controls.Add(new Label
            {
                Text = _session.FullName + Environment.NewLine + _session.Role,
                ForeColor = Color.White,
                Font = new Font(Font.FontFamily, 12F, FontStyle.Bold),
                Width = 210,
                Height = 70
            });

            _content = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            shell.Controls.Add(_content, 1, 0);

            if (_session.Role == "Student")
            {
                Nav(nav, "Browse Societies", ShowStudentSocieties);
                Nav(nav, "Membership Status", ShowStudentMemberships);
                Nav(nav, "Upcoming Events", ShowStudentEvents);
                Nav(nav, "Tickets / Passes", ShowStudentTickets);
                Nav(nav, "Feedback", ShowStudentFeedback);
                Nav(nav, "Announcements", ShowAnnouncements);
                Nav(nav, "Logout", ShowLogin);
                ShowStudentSocieties();
            }
            else if (_session.Role == "SocietyHead")
            {
                Nav(nav, "Society Profile", ShowHeadSocietyProfile);
                Nav(nav, "Membership Requests", ShowHeadMembershipRequests);
                Nav(nav, "Member Lists", ShowHeadMembers);
                Nav(nav, "Events", ShowHeadEvents);
                Nav(nav, "Tasks", ShowHeadTasks);
                Nav(nav, "Reports", ShowHeadReports);
                Nav(nav, "Announcements", ShowAnnouncements);
                Nav(nav, "Logout", ShowLogin);
                ShowHeadSocietyProfile();
            }
            else
            {
                Nav(nav, "Student Accounts", ShowAdminUsers);
                Nav(nav, "Societies", ShowAdminSocieties);
                Nav(nav, "Event Approvals", ShowAdminEventApprovals);
                Nav(nav, "Activity Monitor", ShowAdminActivity);
                Nav(nav, "Reports", ShowAdminReports);
                Nav(nav, "Announcements", ShowAnnouncements);
                Nav(nav, "Logout", ShowLogin);
                ShowAdminReports();
            }
        }

        // Student screens: society browsing, membership status, events, tickets, and feedback.
        private void ShowStudentSocieties()
        {
            RenderGridPage(
                "Browse Societies",
                @"SELECT SocietyId, Name, Category, Description, Status
                  FROM Societies
                  WHERE Status='Approved'
                  ORDER BY Name",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Apply for membership", delegate
                    {
                        var societyId = SelectedInt(grid, "SocietyId");
                        if (societyId == null) return;

                        TryExecute(
                            @"INSERT INTO SocietyMemberships(SocietyId, StudentId)
                              VALUES(@SocietyId, @StudentId)",
                            "Membership request submitted.",
                            new SqlParameter("@SocietyId", societyId.Value),
                            new SqlParameter("@StudentId", _session.UserId));
                        ShowStudentSocieties();
                    }));
                });
        }

        private void ShowStudentMemberships()
        {
            RenderGridPage(
                "Membership Status",
                @"SELECT s.Name AS Society, s.Category, sm.Status, sm.AppliedAt, sm.DecidedAt
                  FROM SocietyMemberships sm
                  INNER JOIN Societies s ON s.SocietyId=sm.SocietyId
                  WHERE sm.StudentId=@StudentId
                  ORDER BY sm.AppliedAt DESC",
                null,
                new SqlParameter("@StudentId", _session.UserId));
        }

        private void ShowStudentEvents()
        {
            RenderGridPage(
                "Upcoming Events",
                @"SELECT e.EventId, s.Name AS Society, e.Title, e.Venue, e.StartDateTime, e.EndDateTime,
                         e.Capacity,
                         (SELECT COUNT(*) FROM EventRegistrations er WHERE er.EventId=e.EventId AND er.Status<>'Cancelled') AS Registered
                  FROM Events e
                  INNER JOIN Societies s ON s.SocietyId=e.SocietyId
                  WHERE e.Status='Approved' AND e.StartDateTime >= SYSUTCDATETIME()
                  ORDER BY e.StartDateTime",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Register for event", delegate
                    {
                        var eventId = SelectedInt(grid, "EventId");
                        if (eventId == null) return;

                        var ticket = "SMS-" + eventId.Value + "-" + _session.UserId + "-" + DateTime.Now.ToString("HHmmss");
                        TryExecute(
                            @"INSERT INTO EventRegistrations(EventId, StudentId, TicketCode)
                              SELECT @EventId, @StudentId, @TicketCode
                              WHERE EXISTS
                              (
                                  SELECT 1
                                  FROM Events e
                                  WHERE e.EventId=@EventId
                                    AND e.Status='Approved'
                                    AND e.Capacity >
                                        (SELECT COUNT(*) FROM EventRegistrations er
                                         WHERE er.EventId=e.EventId AND er.Status<>'Cancelled')
                              )",
                            "Event registration completed. Ticket code: " + ticket,
                            new SqlParameter("@EventId", eventId.Value),
                            new SqlParameter("@StudentId", _session.UserId),
                            new SqlParameter("@TicketCode", ticket));
                        ShowStudentEvents();
                    }));
                });
        }

        private void ShowStudentTickets()
        {
            RenderGridPage(
                "Tickets / Passes",
                @"SELECT er.TicketCode, e.Title, s.Name AS Society, e.Venue, e.StartDateTime, er.Status, er.RegisteredAt
                  FROM EventRegistrations er
                  INNER JOIN Events e ON e.EventId=er.EventId
                  INNER JOIN Societies s ON s.SocietyId=e.SocietyId
                  WHERE er.StudentId=@StudentId
                  ORDER BY e.StartDateTime DESC",
                null,
                new SqlParameter("@StudentId", _session.UserId));
        }

        private void ShowStudentFeedback()
        {
            RenderGridPage(
                "Feedback",
                @"SELECT e.EventId, e.Title, s.Name AS Society, e.StartDateTime
                  FROM EventRegistrations er
                  INNER JOIN Events e ON e.EventId=er.EventId
                  INNER JOIN Societies s ON s.SocietyId=e.SocietyId
                  WHERE er.StudentId=@StudentId AND er.Status IN ('Registered','Attended')
                  ORDER BY e.StartDateTime DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Submit feedback", delegate
                    {
                        var eventId = SelectedInt(grid, "EventId");
                        if (eventId == null) return;

                        using (var dialog = new InputDialog(
                            "Event feedback",
                            new InputDialog.Field("rating", "Rating 1-5", "5"),
                            new InputDialog.Field("comments", "Comments", "", InputDialog.FieldKind.Multiline)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"INSERT INTO Feedback(EventId, StudentId, Rating, Comments)
                                  VALUES(@EventId, @StudentId, @Rating, @Comments)",
                                "Feedback submitted.",
                                new SqlParameter("@EventId", eventId.Value),
                                new SqlParameter("@StudentId", _session.UserId),
                                new SqlParameter("@Rating", ToInt(dialog.Values["rating"], 5)),
                                new SqlParameter("@Comments", dialog.Values["comments"]));
                        }
                    }));
                },
                new SqlParameter("@StudentId", _session.UserId));
        }

        // Society-head screens: profile, members, events, task assignment, and reports.
        private void ShowHeadSocietyProfile()
        {
            RenderGridPage(
                "Society Profile",
                @"SELECT SocietyId, Name, Category, Description, Status, CreatedAt
                  FROM Societies
                  WHERE HeadUserId=@HeadUserId AND Status<>'Deleted'
                  ORDER BY Name",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Create society profile", delegate
                    {
                        using (var dialog = new InputDialog(
                            "Create society profile",
                            new InputDialog.Field("name", "Name"),
                            new InputDialog.Field("category", "Category"),
                            new InputDialog.Field("description", "Description", "", InputDialog.FieldKind.Multiline)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"INSERT INTO Societies(Name, Category, Description, HeadUserId, Status)
                                  VALUES(@Name, @Category, @Description, @HeadUserId, 'Pending')",
                                "Society profile created and sent to admin for approval.",
                                new SqlParameter("@Name", dialog.Values["name"]),
                                new SqlParameter("@Category", dialog.Values["category"]),
                                new SqlParameter("@Description", dialog.Values["description"]),
                                new SqlParameter("@HeadUserId", _session.UserId));
                            ShowHeadSocietyProfile();
                        }
                    }));

                    actions.Controls.Add(SecondaryButton("Update selected", delegate
                    {
                        var societyId = SelectedInt(grid, "SocietyId");
                        if (societyId == null) return;
                        var row = grid.CurrentRow;
                        using (var dialog = new InputDialog(
                            "Update society profile",
                            new InputDialog.Field("name", "Name", Cell(row, "Name")),
                            new InputDialog.Field("category", "Category", Cell(row, "Category")),
                            new InputDialog.Field("description", "Description", Cell(row, "Description"), InputDialog.FieldKind.Multiline)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"UPDATE Societies
                                  SET Name=@Name, Category=@Category, Description=@Description
                                  WHERE SocietyId=@SocietyId AND HeadUserId=@HeadUserId",
                                "Society profile updated.",
                                new SqlParameter("@Name", dialog.Values["name"]),
                                new SqlParameter("@Category", dialog.Values["category"]),
                                new SqlParameter("@Description", dialog.Values["description"]),
                                new SqlParameter("@SocietyId", societyId.Value),
                                new SqlParameter("@HeadUserId", _session.UserId));
                            ShowHeadSocietyProfile();
                        }
                    }));
                },
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        private void ShowHeadMembershipRequests()
        {
            RenderGridPage(
                "Membership Requests",
                @"SELECT sm.MembershipId, s.Name AS Society, u.FullName, u.Email, st.RegistrationNo,
                         st.Department, st.Semester, sm.Status, sm.AppliedAt
                  FROM SocietyMemberships sm
                  INNER JOIN Societies s ON s.SocietyId=sm.SocietyId
                  INNER JOIN Users u ON u.UserId=sm.StudentId
                  LEFT JOIN Students st ON st.StudentId=u.UserId
                  WHERE s.HeadUserId=@HeadUserId AND sm.Status='Pending'
                  ORDER BY sm.AppliedAt",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Approve", delegate { DecideMembership(grid, "Approved"); }));
                    actions.Controls.Add(SecondaryButton("Reject", delegate { DecideMembership(grid, "Rejected"); }));
                },
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        // Updates membership request status after a society head approves or rejects it.
        private void DecideMembership(DataGridView grid, string status)
        {
            var membershipId = SelectedInt(grid, "MembershipId");
            if (membershipId == null) return;
            TryExecute(
                @"UPDATE SocietyMemberships
                  SET Status=@Status, DecidedAt=SYSUTCDATETIME()
                  WHERE MembershipId=@MembershipId",
                "Membership request " + status.ToLowerInvariant() + ".",
                new SqlParameter("@Status", status),
                new SqlParameter("@MembershipId", membershipId.Value));
            ShowHeadMembershipRequests();
        }

        private void ShowHeadMembers()
        {
            RenderGridPage(
                "Member Lists",
                @"SELECT s.Name AS Society, u.UserId, u.FullName, u.Email, st.RegistrationNo,
                         st.Department, st.Semester, sm.AppliedAt
                  FROM SocietyMemberships sm
                  INNER JOIN Societies s ON s.SocietyId=sm.SocietyId
                  INNER JOIN Users u ON u.UserId=sm.StudentId
                  LEFT JOIN Students st ON st.StudentId=u.UserId
                  WHERE s.HeadUserId=@HeadUserId AND sm.Status='Approved'
                  ORDER BY s.Name, u.FullName",
                null,
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        private void ShowHeadEvents()
        {
            RenderGridPage(
                "Events",
                @"SELECT e.EventId, s.Name AS Society, e.Title, e.Venue, e.StartDateTime, e.EndDateTime,
                         e.Capacity, e.Status
                  FROM Events e
                  INNER JOIN Societies s ON s.SocietyId=e.SocietyId
                  WHERE s.HeadUserId=@HeadUserId
                  ORDER BY e.StartDateTime DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Create event", CreateHeadEventButton));
                    actions.Controls.Add(SecondaryButton("Update selected", delegate
                    {
                        var eventId = SelectedInt(grid, "EventId");
                        if (eventId == null) return;
                        var row = grid.CurrentRow;
                        using (var dialog = new InputDialog(
                            "Update event",
                            new InputDialog.Field("title", "Title", Cell(row, "Title")),
                            new InputDialog.Field("venue", "Venue", Cell(row, "Venue")),
                            new InputDialog.Field("start", "Start", Cell(row, "StartDateTime"), InputDialog.FieldKind.DateTime),
                            new InputDialog.Field("end", "End", Cell(row, "EndDateTime"), InputDialog.FieldKind.DateTime),
                            new InputDialog.Field("capacity", "Capacity", Cell(row, "Capacity"))))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"UPDATE Events
                                  SET Title=@Title, Venue=@Venue, StartDateTime=@Start, EndDateTime=@End,
                                      Capacity=@Capacity, Status='PendingApproval'
                                  WHERE EventId=@EventId AND SocietyId IN
                                      (SELECT SocietyId FROM Societies WHERE HeadUserId=@HeadUserId)",
                                "Event updated and sent back for admin approval.",
                                new SqlParameter("@Title", dialog.Values["title"]),
                                new SqlParameter("@Venue", dialog.Values["venue"]),
                                new SqlParameter("@Start", DateTime.Parse(dialog.Values["start"])),
                                new SqlParameter("@End", DateTime.Parse(dialog.Values["end"])),
                                new SqlParameter("@Capacity", ToInt(dialog.Values["capacity"], 1)),
                                new SqlParameter("@EventId", eventId.Value),
                                new SqlParameter("@HeadUserId", _session.UserId));
                            ShowHeadEvents();
                        }
                    }));
                    actions.Controls.Add(SecondaryButton("Cancel selected", delegate
                    {
                        var eventId = SelectedInt(grid, "EventId");
                        if (eventId == null) return;
                        TryExecute(
                            @"UPDATE Events SET Status='Cancelled'
                              WHERE EventId=@EventId AND SocietyId IN
                                  (SELECT SocietyId FROM Societies WHERE HeadUserId=@HeadUserId)",
                            "Event cancelled.",
                            new SqlParameter("@EventId", eventId.Value),
                            new SqlParameter("@HeadUserId", _session.UserId));
                        ShowHeadEvents();
                    }));
                },
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        // Creates an event request that must still be approved by the administrator.
        private void CreateHeadEventButton(object sender, EventArgs e)
        {
            var societies = Database.Query(
                @"SELECT SocietyId, Name FROM Societies
                  WHERE HeadUserId=@HeadUserId AND Status='Approved'
                  ORDER BY Name",
                new SqlParameter("@HeadUserId", _session.UserId));

            if (societies.Rows.Count == 0)
            {
                Error("You need an approved society before creating events.");
                return;
            }

            using (var dialog = new InputDialog(
                "Create event",
                new InputDialog.Field("societyId", "Society ID", societies.Rows[0]["SocietyId"].ToString()),
                new InputDialog.Field("title", "Title"),
                new InputDialog.Field("description", "Description", "", InputDialog.FieldKind.Multiline),
                new InputDialog.Field("venue", "Venue"),
                new InputDialog.Field("start", "Start", "", InputDialog.FieldKind.DateTime),
                new InputDialog.Field("end", "End", DateTime.Now.AddDays(7).AddHours(2).ToString("yyyy-MM-dd HH:mm:ss"), InputDialog.FieldKind.DateTime),
                new InputDialog.Field("capacity", "Capacity", "50")))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                TryExecute(
                    @"INSERT INTO Events(SocietyId, Title, Description, Venue, StartDateTime, EndDateTime, Capacity, Status, CreatedByUserId)
                      SELECT s.SocietyId, @Title, @Description, @Venue, @Start, @End, @Capacity, 'PendingApproval', @CreatedBy
                      FROM Societies s
                      WHERE s.SocietyId=@SocietyId AND s.HeadUserId=@HeadUserId AND s.Status='Approved'",
                    "Event created and sent to admin for approval.",
                    new SqlParameter("@SocietyId", ToInt(dialog.Values["societyId"], 0)),
                    new SqlParameter("@Title", dialog.Values["title"]),
                    new SqlParameter("@Description", dialog.Values["description"]),
                    new SqlParameter("@Venue", dialog.Values["venue"]),
                    new SqlParameter("@Start", DateTime.Parse(dialog.Values["start"])),
                    new SqlParameter("@End", DateTime.Parse(dialog.Values["end"])),
                    new SqlParameter("@Capacity", ToInt(dialog.Values["capacity"], 1)),
                    new SqlParameter("@CreatedBy", _session.UserId),
                    new SqlParameter("@HeadUserId", _session.UserId));
                ShowHeadEvents();
            }
        }

        private void ShowHeadTasks()
        {
            RenderGridPage(
                "Tasks",
                @"SELECT t.TaskId, s.Name AS Society, t.Title, t.Description, u.FullName AS AssignedTo,
                         t.DueDate, t.Status, t.CreatedAt
                  FROM Tasks t
                  INNER JOIN Societies s ON s.SocietyId=t.SocietyId
                  INNER JOIN Users u ON u.UserId=t.AssignedToUserId
                  WHERE s.HeadUserId=@HeadUserId
                  ORDER BY t.CreatedAt DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Assign task", delegate
                    {
                        using (var dialog = new InputDialog(
                            "Assign task",
                            new InputDialog.Field("societyId", "Society ID"),
                            new InputDialog.Field("studentId", "Member user ID"),
                            new InputDialog.Field("title", "Title"),
                            new InputDialog.Field("description", "Description", "", InputDialog.FieldKind.Multiline),
                            new InputDialog.Field("due", "Due date", "", InputDialog.FieldKind.DateTime)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"INSERT INTO Tasks(SocietyId, Title, Description, AssignedToUserId, AssignedByUserId, DueDate)
                                  SELECT @SocietyId, @Title, @Description, @AssignedTo, @AssignedBy, @DueDate
                                  WHERE EXISTS
                                  (
                                      SELECT 1
                                      FROM Societies s
                                      WHERE s.SocietyId=@SocietyId
                                        AND s.HeadUserId=@HeadUserId
                                        AND s.Status='Approved'
                                  )
                                  AND EXISTS
                                  (
                                      SELECT 1
                                      FROM SocietyMemberships sm
                                      WHERE sm.SocietyId=@SocietyId
                                        AND sm.StudentId=@AssignedTo
                                        AND sm.Status='Approved'
                                  )",
                                "Task assigned.",
                                new SqlParameter("@SocietyId", ToInt(dialog.Values["societyId"], 0)),
                                new SqlParameter("@Title", dialog.Values["title"]),
                                new SqlParameter("@Description", dialog.Values["description"]),
                                new SqlParameter("@AssignedTo", ToInt(dialog.Values["studentId"], 0)),
                                new SqlParameter("@AssignedBy", _session.UserId),
                                new SqlParameter("@DueDate", DateTime.Parse(dialog.Values["due"])),
                                new SqlParameter("@HeadUserId", _session.UserId));
                            ShowHeadTasks();
                        }
                    }));

                    actions.Controls.Add(SecondaryButton("Mark done", delegate
                    {
                        var taskId = SelectedInt(grid, "TaskId");
                        if (taskId == null) return;
                        TryExecute(
                            @"UPDATE Tasks SET Status='Done'
                              WHERE TaskId=@TaskId AND SocietyId IN
                                  (SELECT SocietyId FROM Societies WHERE HeadUserId=@HeadUserId)",
                            "Task marked done.",
                            new SqlParameter("@TaskId", taskId.Value),
                            new SqlParameter("@HeadUserId", _session.UserId));
                        ShowHeadTasks();
                    }));
                },
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        private void ShowHeadReports()
        {
            RenderGridPage(
                "Society Reports",
                @"SELECT s.Name AS Society, s.Status,
                         COUNT(DISTINCT CASE WHEN sm.Status='Approved' THEN sm.StudentId END) AS ActiveMembers,
                         COUNT(DISTINCT CASE WHEN sm.Status='Pending' THEN sm.StudentId END) AS PendingMembers,
                         COUNT(DISTINCT e.EventId) AS TotalEvents,
                         COUNT(DISTINCT er.RegistrationId) AS EventRegistrations,
                         COUNT(DISTINCT t.TaskId) AS Tasks
                  FROM Societies s
                  LEFT JOIN SocietyMemberships sm ON sm.SocietyId=s.SocietyId
                  LEFT JOIN Events e ON e.SocietyId=s.SocietyId
                  LEFT JOIN EventRegistrations er ON er.EventId=e.EventId
                  LEFT JOIN Tasks t ON t.SocietyId=s.SocietyId
                  WHERE s.HeadUserId=@HeadUserId
                  GROUP BY s.Name, s.Status
                  ORDER BY s.Name",
                null,
                new SqlParameter("@HeadUserId", _session.UserId));
        }

        // Admin screens: accounts, societies, event approvals, activity, and reports.
        private void ShowAdminUsers()
        {
            RenderGridPage(
                "Student Accounts",
                @"SELECT u.UserId, u.FullName, u.Email, u.Role, u.Status,
                         st.RegistrationNo, st.Department, st.Semester, u.CreatedAt
                  FROM Users u
                  LEFT JOIN Students st ON st.StudentId=u.UserId
                  ORDER BY u.CreatedAt DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Create society head", delegate
                    {
                        using (var dialog = new InputDialog(
                            "Create society head",
                            new InputDialog.Field("name", "Full name"),
                            new InputDialog.Field("email", "Email"),
                            new InputDialog.Field("password", "Password", "", InputDialog.FieldKind.Password)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            TryExecute(
                                @"INSERT INTO Users(FullName, Email, PasswordHash, Role, Status)
                                  VALUES(@FullName, @Email, @PasswordHash, 'SocietyHead', 'Active')",
                                "Society head account created.",
                                new SqlParameter("@FullName", dialog.Values["name"]),
                                new SqlParameter("@Email", dialog.Values["email"]),
                                new SqlParameter("@PasswordHash", Crypto.HashPassword(dialog.Values["password"])));
                            ShowAdminUsers();
                        }
                    }));

                    actions.Controls.Add(SecondaryButton("Suspend / activate", delegate
                    {
                        var userId = SelectedInt(grid, "UserId");
                        if (userId == null) return;
                        TryExecute(
                            @"UPDATE Users
                              SET Status = CASE WHEN Status='Active' THEN 'Suspended' ELSE 'Active' END
                              WHERE UserId=@UserId AND Role<>'Admin'",
                            "Account status updated.",
                            new SqlParameter("@UserId", userId.Value));
                        ShowAdminUsers();
                    }));
                });
        }

        private void ShowAdminSocieties()
        {
            RenderGridPage(
                "Societies",
                @"SELECT s.SocietyId, s.Name, s.Category, s.Description, h.FullName AS Head, s.Status, s.CreatedAt
                  FROM Societies s
                  LEFT JOIN Users h ON h.UserId=s.HeadUserId
                  WHERE s.Status<>'Deleted'
                  ORDER BY s.CreatedAt DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Approve", delegate { UpdateSocietyStatus(grid, "Approved"); }));
                    actions.Controls.Add(SecondaryButton("Suspend", delegate { UpdateSocietyStatus(grid, "Suspended"); }));
                    actions.Controls.Add(SecondaryButton("Delete", delegate { UpdateSocietyStatus(grid, "Deleted"); }));
                });
        }

        // Changes society lifecycle state while preserving historical records.
        private void UpdateSocietyStatus(DataGridView grid, string status)
        {
            var societyId = SelectedInt(grid, "SocietyId");
            if (societyId == null) return;
            TryExecute(
                "UPDATE Societies SET Status=@Status WHERE SocietyId=@SocietyId",
                "Society status updated.",
                new SqlParameter("@Status", status),
                new SqlParameter("@SocietyId", societyId.Value));
            ShowAdminSocieties();
        }

        private void ShowAdminEventApprovals()
        {
            RenderGridPage(
                "Event Approvals",
                @"SELECT e.EventId, s.Name AS Society, e.Title, e.Venue, e.StartDateTime, e.EndDateTime,
                         e.Capacity, e.Status, u.FullName AS RequestedBy
                  FROM Events e
                  INNER JOIN Societies s ON s.SocietyId=e.SocietyId
                  INNER JOIN Users u ON u.UserId=e.CreatedByUserId
                  ORDER BY CASE WHEN e.Status='PendingApproval' THEN 0 ELSE 1 END, e.StartDateTime DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    actions.Controls.Add(PrimaryButton("Approve", delegate { UpdateEventStatus(grid, "Approved"); }));
                    actions.Controls.Add(SecondaryButton("Reject", delegate { UpdateEventStatus(grid, "Rejected"); }));
                });
        }

        // Changes event approval status from the administration dashboard.
        private void UpdateEventStatus(DataGridView grid, string status)
        {
            var eventId = SelectedInt(grid, "EventId");
            if (eventId == null) return;
            TryExecute(
                "UPDATE Events SET Status=@Status WHERE EventId=@EventId",
                "Event " + status.ToLowerInvariant() + ".",
                new SqlParameter("@Status", status),
                new SqlParameter("@EventId", eventId.Value));
            ShowAdminEventApprovals();
        }

        private void ShowAdminActivity()
        {
            RenderGridPage(
                "Activity Monitor",
                @"SELECT TOP 300 al.AuditLogId, u.FullName, u.Role, al.ActionName, al.Details, al.CreatedAt
                  FROM AuditLogs al
                  LEFT JOIN Users u ON u.UserId=al.UserId
                  ORDER BY al.CreatedAt DESC",
                null);
        }

        private void ShowAdminReports()
        {
            RenderGridPage(
                "University-wide Reports",
                @"SELECT s.Name AS Society, s.Category, s.Status,
                         COUNT(DISTINCT CASE WHEN sm.Status='Approved' THEN sm.StudentId END) AS ActiveMembers,
                         COUNT(DISTINCT CASE WHEN sm.Status='Pending' THEN sm.StudentId END) AS PendingMembers,
                         COUNT(DISTINCT e.EventId) AS Events,
                         COUNT(DISTINCT CASE WHEN e.Status='Approved' THEN e.EventId END) AS ApprovedEvents,
                         COUNT(DISTINCT er.RegistrationId) AS EventRegistrations,
                         COUNT(DISTINCT f.FeedbackId) AS FeedbackCount,
                         CAST(AVG(CAST(f.Rating AS DECIMAL(4,2))) AS DECIMAL(4,2)) AS AvgRating
                  FROM Societies s
                  LEFT JOIN SocietyMemberships sm ON sm.SocietyId=s.SocietyId
                  LEFT JOIN Events e ON e.SocietyId=s.SocietyId
                  LEFT JOIN EventRegistrations er ON er.EventId=e.EventId
                  LEFT JOIN Feedback f ON f.EventId=e.EventId
                  WHERE s.Status<>'Deleted'
                  GROUP BY s.Name, s.Category, s.Status
                  ORDER BY s.Name",
                null);
        }

        // Shared announcement screen with role-specific posting permissions.
        private void ShowAnnouncements()
        {
            RenderGridPage(
                "Announcements",
                @"SELECT a.AnnouncementId, ISNULL(s.Name, 'University') AS Scope, a.Title, a.Body,
                         u.FullName AS PostedBy, a.CreatedAt
                  FROM Announcements a
                  LEFT JOIN Societies s ON s.SocietyId=a.SocietyId
                  INNER JOIN Users u ON u.UserId=a.CreatedByUserId
                  ORDER BY a.CreatedAt DESC",
                delegate(DataGridView grid, FlowLayoutPanel actions)
                {
                    if (_session.Role == "Student") return;

                    actions.Controls.Add(PrimaryButton("Post announcement", delegate
                    {
                        using (var dialog = new InputDialog(
                            "Post announcement",
                            new InputDialog.Field("societyId", "Society ID blank=university"),
                            new InputDialog.Field("title", "Title"),
                            new InputDialog.Field("body", "Body", "", InputDialog.FieldKind.Multiline)))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            if (_session.Role == "Admin")
                            {
                                var societyValue = string.IsNullOrWhiteSpace(dialog.Values["societyId"])
                                    ? (object)DBNull.Value
                                    : ToInt(dialog.Values["societyId"], 0);

                                TryExecute(
                                    @"INSERT INTO Announcements(SocietyId, Title, Body, CreatedByUserId)
                                      VALUES(@SocietyId, @Title, @Body, @CreatedBy)",
                                    "Announcement posted.",
                                    new SqlParameter("@SocietyId", societyValue),
                                    new SqlParameter("@Title", dialog.Values["title"]),
                                    new SqlParameter("@Body", dialog.Values["body"]),
                                    new SqlParameter("@CreatedBy", _session.UserId));
                            }
                            else
                            {
                                if (string.IsNullOrWhiteSpace(dialog.Values["societyId"]))
                                {
                                    Error("Society heads must enter one of their approved Society IDs.");
                                    return;
                                }

                                TryExecute(
                                    @"INSERT INTO Announcements(SocietyId, Title, Body, CreatedByUserId)
                                      SELECT s.SocietyId, @Title, @Body, @CreatedBy
                                      FROM Societies s
                                      WHERE s.SocietyId=@SocietyId
                                        AND s.HeadUserId=@HeadUserId
                                        AND s.Status='Approved'",
                                    "Announcement posted.",
                                    new SqlParameter("@SocietyId", ToInt(dialog.Values["societyId"], 0)),
                                    new SqlParameter("@Title", dialog.Values["title"]),
                                    new SqlParameter("@Body", dialog.Values["body"]),
                                    new SqlParameter("@CreatedBy", _session.UserId),
                                    new SqlParameter("@HeadUserId", _session.UserId));
                            }
                            ShowAnnouncements();
                        }
                    }));
                });
        }

        // Shared grid renderer used by most dashboards to reduce repeated UI setup.
        private void RenderGridPage(string title, string sql, Action<DataGridView, FlowLayoutPanel> configureActions, params SqlParameter[] parameters)
        {
            _content.Controls.Clear();

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22),
                ColumnCount = 1,
                RowCount = 3
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _content.Controls.Add(layout);

            layout.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            });

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            layout.Controls.Add(actions);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                DataSource = Database.Query(sql, parameters)
            };
            layout.Controls.Add(grid);

            configureActions?.Invoke(grid, actions);
            actions.Controls.Add(SecondaryButton("Refresh", delegate { RenderGridPage(title, sql, configureActions, parameters); }));
        }

        // Runs a database command and reports success, no-op, or error feedback to the user.
        private void TryExecute(string sql, string successMessage, params SqlParameter[] parameters)
        {
            try
            {
                var affected = Database.Execute(sql, parameters);
                if (affected == 0)
                {
                    Info("No records changed. Check the selected ID, permissions, status, or capacity.");
                    return;
                }

                Database.Log(_session == null ? (int?)null : _session.UserId, "DataChanged", successMessage);
                Info(successMessage);
            }
            catch (Exception ex)
            {
                Error(ex.Message);
            }
        }

        // Adds one side-navigation command button to the current dashboard.
        private void Nav(FlowLayoutPanel nav, string text, Action action)
        {
            var button = new Button
            {
                Text = text,
                Width = 210,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = Color.White
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += delegate { action(); };
            nav.Controls.Add(button);
        }

        private Button PrimaryButton(string text)
        {
            return PrimaryButton(text, null);
        }

        private Button PrimaryButton(string text, EventHandler click)
        {
            var button = new Button
            {
                Text = text,
                Width = 160,
                Height = 36,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 0;
            if (click != null) button.Click += click;
            return button;
        }

        private Button SecondaryButton(string text)
        {
            return SecondaryButton(text, null);
        }

        private Button SecondaryButton(string text, EventHandler click)
        {
            var button = new Button
            {
                Text = text,
                Width = 150,
                Height = 36,
                BackColor = Color.FromArgb(229, 231, 235),
                ForeColor = Color.FromArgb(31, 41, 55),
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 0;
            if (click != null) button.Click += click;
            return button;
        }

        // Reads the selected grid row ID and safely handles missing selections.
        private static int? SelectedInt(DataGridView grid, string column)
        {
            if (grid.CurrentRow == null || !grid.Columns.Contains(column))
            {
                MessageBox.Show("Select a row first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            return Convert.ToInt32(grid.CurrentRow.Cells[column].Value);
        }

        // Reads a grid cell as text while safely handling null and database-null values.
        private static string Cell(DataGridViewRow row, string column)
        {
            if (row == null || !row.DataGridView.Columns.Contains(column))
                return string.Empty;

            var value = row.Cells[column].Value;
            return value == null || value == DBNull.Value ? string.Empty : value.ToString();
        }

        // Parses numeric user input while preserving a safe fallback value.
        private static int ToInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }

        private static void Info(string message)
        {
            MessageBox.Show(message, "Societies Management System", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void Error(string message)
        {
            MessageBox.Show(message, "Societies Management System", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
