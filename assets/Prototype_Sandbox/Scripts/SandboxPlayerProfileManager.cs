using System;
using UnityEngine;

#if FIREBASE_AUTH && GOOGLE_SIGNIN
using Firebase.Auth;
using Firebase.Extensions;
using Google;
#endif

namespace NIC2.Prototype
{
    public sealed class SandboxPlayerProfileManager : MonoBehaviour
    {
        private const string NameKey = "NIC2_Profile_Name";
        private const string EmailKey = "NIC2_Profile_Email";
        private const string UidKey = "NIC2_Profile_Uid";
        public string WebClientId;
        public string DisplayName { get; private set; }
        public string Email { get; private set; }
        public string UserId { get; private set; }
        public string Status { get; private set; }
        public bool IsGoogleSignedIn { get { return !string.IsNullOrEmpty(UserId); } }
        public event Action ProfileChanged;

        private void Awake()
        {
            TextAsset webClientId = Resources.Load<TextAsset>("GoogleWebClientId");
            WebClientId = webClientId != null ? webClientId.text.Trim() : "";
            DisplayName = PlayerPrefs.GetString(NameKey, "Người chơi");
            Email = PlayerPrefs.GetString(EmailKey, "");
            UserId = PlayerPrefs.GetString(UidKey, "");
            Status = IsGoogleSignedIn ? "Đã đăng nhập Google" : "Hồ sơ khách trên thiết bị này";
        }

        public void SignInWithGoogle()
        {
#if FIREBASE_AUTH && GOOGLE_SIGNIN
            if (string.IsNullOrEmpty(WebClientId))
            {
                Status = "Thiếu Web Client ID trong Firebase.";
                NotifyChanged();
                return;
            }
            GoogleSignIn.Configuration = new GoogleSignInConfiguration { WebClientId = WebClientId, RequestIdToken = true, RequestEmail = true };
            GoogleSignIn.DefaultInstance.SignIn().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    Status = "Đăng nhập Google thất bại hoặc đã hủy.";
                    NotifyChanged();
                    return;
                }
                Credential credential = GoogleAuthProvider.GetCredential(task.Result.IdToken, null);
                FirebaseAuth.DefaultInstance.SignInWithCredentialAsync(credential).ContinueWithOnMainThread(authTask =>
                {
                    if (authTask.IsFaulted || authTask.IsCanceled)
                    {
                        Status = "Firebase không xác thực được tài khoản.";
                    }
                    else
                    {
                        FirebaseUser user = authTask.Result;
                        DisplayName = user.DisplayName;
                        Email = user.Email;
                        UserId = user.UserId;
                        PlayerPrefs.SetString(NameKey, DisplayName ?? "Người chơi");
                        PlayerPrefs.SetString(EmailKey, Email ?? "");
                        PlayerPrefs.SetString(UidKey, UserId);
                        PlayerPrefs.Save();
                        Status = "Đã đăng nhập Google";
                    }
                    NotifyChanged();
                });
            });
#else
            Status = "Chưa cài Google Sign-In và Firebase Auth SDK.";
            NotifyChanged();
#endif
        }

        public void SignOut()
        {
#if FIREBASE_AUTH && GOOGLE_SIGNIN
            FirebaseAuth.DefaultInstance.SignOut();
            GoogleSignIn.DefaultInstance.SignOut();
#endif
            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.DeleteKey(EmailKey);
            PlayerPrefs.DeleteKey(UidKey);
            DisplayName = "Người chơi";
            Email = "";
            UserId = "";
            Status = "Đã đăng xuất";
            PlayerPrefs.Save();
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (ProfileChanged != null) ProfileChanged();
        }
    }
}
