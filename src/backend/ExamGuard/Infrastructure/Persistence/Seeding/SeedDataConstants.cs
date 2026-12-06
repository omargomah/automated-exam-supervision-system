namespace Infrastructure.Persistence.Seeding
{
    internal static class SeedDataConstants
    {
        public const int RandomSeed = 42;

        // Development-only password used for all seeded Identity users.
        public const string DevOnlyDefaultPassword = "ExamGuard@Dev2026!";

        public const string EmailDomain = "examguard.test";

        public static readonly string[] EgyptianFirstNames =
        {
            "Ahmed", "Mohamed", "Mahmoud", "Omar", "Youssef",
            "Mostafa", "Khaled", "Tarek", "Karim", "Hassan",
            "Hussein", "Ibrahim", "Ali", "Amr", "Sherif",
            "Hossam", "Ramy", "Wael", "Ziad", "Marwan",
            "Nour", "Salma", "Mariam", "Yara", "Hana",
            "Farah", "Nadine", "Habiba", "Malak", "Dina",
            "Menna", "Rana", "Yasmin", "Aya", "Sara",
            "Laila", "Jana", "Reem", "Heba", "Noha"
        };

        public static readonly string[] EgyptianLastNames =
        {
            "El-Sayed", "Hassan", "Ibrahim", "Mahmoud", "Mansour",
            "Abdelrahman", "Farouk", "Soliman", "Nasser", "Kamel",
            "Mostafa", "El-Masry", "Fouad", "Shaker", "Samir",
            "Gamal", "Adel", "Tawfik", "Zaki", "Badr",
            "Metwally", "Hegazy", "El-Shenawy", "El-Kholy", "Ashraf",
            "Magdy", "Ragab", "Saad", "Fathy", "Barakat"
        };

        public static readonly (string Name, int Rows, int Columns)[] ClassroomDefinitions =
        {
            ("Hall A-101", 4, 5),
            ("Hall A-102", 4, 5),
            ("Hall A-103", 4, 4),
            ("Hall B-201", 4, 5),
            ("Hall B-202", 4, 5),
            ("Lecture Room B-204", 4, 4),
            ("Lecture Room C-301", 4, 5),
            ("Lecture Room C-302", 4, 5),
            ("Lab 1", 4, 4),
            ("Lab 2", 4, 4),
            ("Lab 3", 4, 5),
            ("Lab 4", 4, 4),
            ("Seminar Room D-101", 4, 4),
            ("Main Hall E-01", 4, 5),
            ("Engineering Hall F-105", 4, 5)
        };

        public static readonly string[] CourseTitles =
        {
            "Database Systems",
            "Operating Systems",
            "Computer Networks",
            "Data Structures & Algorithms",
            "Software Engineering",
            "Artificial Intelligence",
            "Computer Architecture",
            "Compilers",
            "Cybersecurity Fundamentals",
            "Distributed Systems",
            "Machine Learning",
            "Web Engineering",
            "Linear Algebra",
            "Discrete Mathematics",
            "Digital Logic Design",
            "Microprocessors",
            "Cloud Computing",
            "Human-Computer Interaction",
            "Embedded Systems",
            "Information Retrieval"
        };

        public static readonly string[] ExamTypes =
        {
            "Midterm",
            "Final",
            "Quiz 1",
            "Quiz 2",
            "Practical Exam"
        };

        // Constants.TelemetryNode.FirmwareVersionMaxLength is 5.
        public static readonly string[] FirmwareVersions =
        {
            "1.0.0", "1.1.0", "1.2.0", "1.2.1", "2.0.0", "2.1.0"
        };

        public static readonly string[] ConfirmedReviewerNotes =
        {
            "Verified unauthorized mobile device on desk during exam.",
            "Student repeatedly looked away toward adjacent desk; warning issued.",
            "Confirmed second person visible in frame; incident logged.",
            "Strong RF burst corroborated with suspicious BLE device proximity.",
            "Audio anomaly confirmed as verbal communication near seat.",
            "Student left camera frame without proctor permission.",
            "Fused RF and acoustic spike verified by floor proctor."
        };

        public static readonly string[] RejectedReviewerNotes =
        {
            "False positive: glare on desk surface triggered phone detection.",
            "Student briefly stretched; no unauthorized material observed.",
            "Background corridor noise outside exam hall.",
            "Reflections from glasses caused brief gaze misdetection.",
            "Transient Wi-Fi beacon from nearby hallway router; cleared.",
            "Proctor walked behind student during routine check."
        };
    }
}
