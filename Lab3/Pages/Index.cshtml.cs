using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Lab3.Pages;

public class IndexModel : PageModel
{
    public List<Student> Students { get; set; } = new();

    public void OnGet()
    {
        Students = new List<Student>
        {
            new Student { Number = 1, Name = "Miray Yüce", Midterm = 78, Final = 85 },
            new Student { Number = 2, Name = "Alp Aydın", Midterm = 65, Final = 70 },
            new Student { Number = 3, Name = "Şesu", Midterm = 90, Final = 92 }
        };
    }
}

public class Student
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public int Midterm { get; set; }
    public int Final { get; set; }
}