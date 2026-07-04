using System.ComponentModel.DataAnnotations;

namespace SteamMatchMaker.Models
{
    public class UserGamePreference
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public int GameId { get; set; }
        public Game Game { get; set; }

        [Required]
        [MaxLength(20)]
        public string PreferenceType { get; set; }

        public int Playtime { get; set; }
    }
}