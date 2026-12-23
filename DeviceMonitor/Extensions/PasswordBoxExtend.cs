using Microsoft.Xaml.Behaviors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DeviceMonitor1.Extensions
{
    public class PasswordBoxExtend
    {
        public static string GetPwd(DependencyObject obj)
        {
            return (string)obj.GetValue(PwdProperty);
        }

        public static void SetPwd(DependencyObject obj, string value)
        {
            obj.SetValue(PwdProperty, value);
        }

        public static readonly DependencyProperty PwdProperty =
            DependencyProperty.RegisterAttached(
                "Pwd", typeof(string), typeof(PasswordBoxExtend),
                new PropertyMetadata("", OnPwdChanged));

        private static void OnPwdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not PasswordBox pwdBox) return;

            string newPwd = (string)e.NewValue ?? string.Empty;
            if (pwdBox.Password != newPwd)
            {
                pwdBox.Password = newPwd;
            }
        }
    }

    //监听 PasswordBox 输入，把 Password 同步回附加属性，触发双向绑定
    public class PasswordBoxBehavior : Behavior<PasswordBox>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.PasswordChanged += OnPasswordChanged;
        }

        private void OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (sender is not PasswordBox passwordBox) return;

            string password = PasswordBoxExtend.GetPwd(passwordBox);
            if (passwordBox.Password != password)
            {
                PasswordBoxExtend.SetPwd(passwordBox, passwordBox.Password);
            }
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();
            AssociatedObject.PasswordChanged -= OnPasswordChanged;
        }

    }
}
