using System.ComponentModel.DataAnnotations;

namespace SteamMatchMaker.Models.ViewModels
{
    public class PartnerCardViewModel
    {
        [Required(ErrorMessage = "暱稱是必填的喔！")]
        [MaxLength(50)]
        [Display(Name = "玩家暱稱")]
        public string Nickname { get; set; }

        [Display(Name = "年齡 (可選)")]
        public int? Age { get; set; }

        [MaxLength(50)]
        [Display(Name = "Discord 帳號 (可選)")]
        public string? DiscordId { get; set; }

        [MaxLength(200)]
        [Display(Name = "Steam 社群連結 (可選)")]
        public string? SteamProfileUrl { get; set; }

        public List<int> FavoriteGameIds { get; set; } = new List<int>();
        public List<int> LikedGameIds { get; set; } = new List<int>();
        public List<int> WantToPlayGameIds { get; set; } = new List<int>();
    }
}