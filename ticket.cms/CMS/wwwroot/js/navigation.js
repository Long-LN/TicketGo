const $body = $('body');
const $toggleSwitch = $('#checkboxToggleDarkMode');
const $navbar = $('nav.main-header');
const $sidebar = $('aside.main-sidebar');
$(document).ready(function () {
    initTheme();
    setLayoutPageTitle($('#layoutPageTitle').data('title'));
    $('#btnLogOut').click(function () {
        logOut();
    });
});
function setLayoutPageTitle(titleText) {
    const $layoutPageTitle = $('#layoutPageTitle');
    if (!$layoutPageTitle.length) {
        return;
    }

    const resolvedTitle = titleText == null ? '' : titleText.toString().trim();
    $layoutPageTitle.text(resolvedTitle);

    if (resolvedTitle) {
        document.title = resolvedTitle;
    }
}

function setDarkMode(isDark) {
    if (isDark) {
        $('body').addClass('dark-mode');
        $('nav.main-header').removeClass('navbar-white navbar-light').addClass('navbar-dark navbar-black');
        //$('aside.main-sidebar').removeClass('sidebar-light-primary').addClass('sidebar-dark-primary');
        $('#checkboxToggleDarkMode').prop('checked', true);
        localStorage.setItem('theme-preference', 'dark');
    } else {
        $('body').removeClass('dark-mode');
        $('nav.main-header').removeClass('navbar-dark navbar-black').addClass('navbar-white navbar-light');
        //$('aside.main-sidebar').removeClass('sidebar-dark-primary').addClass('sidebar-light-primary');
        $('#checkboxToggleDarkMode').prop('checked', false);
        localStorage.setItem('theme-preference', 'light');
    }
}

function initTheme() {
    const savedTheme = localStorage.getItem('theme-preference');
    if (savedTheme !== null) {
        setDarkMode(savedTheme === 'dark');
    } else {
        setDarkMode(false);
    }
    $('#checkboxToggleDarkMode').on('change', function () {
        setDarkMode($(this).is(':checked'));
    });
}

function logOut() {
    Swal.fire({
        title: 'Đăng xuất',
        text: "Đăng xuất tài khoản này?",
        icon: 'error',
        showCancelButton: true,
        confirmButtonColor: '#dd4b39',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'Đăng xuất',
        cancelButtonText: 'Hủy bỏ',
        showLoaderOnConfirm: true,
        preConfirm: (resolve, reject) => {
            return $.ajax({
                type: 'GET',
                url: UrlRoot + "Account/LogOutTask",
                data: {},
                processData: true,
                crossDomain: true,
                xhrFields: { withCredentials: true },
                cache: false,
                success: function (data) {
                    Swal.fire({
                        toast: true,
                        position: 'top',
                        icon: 'success',
                        title: 'Đăng xuất thành công',
                        showConfirmButton: false,
                        timer: 2000
                    });
                    resolve();
                },
                error: function (error) {
                    console.error(error);
                    Swal.fire({
                        toast: true,
                        position: 'top',
                        icon: 'error',
                        title: 'Có lỗi xảy ra',
                        showConfirmButton: false,
                        timer: 2000
                    });
                    reject();
                }
            });
        },
        allowOutsideClick: () => !Swal.isLoading()
    }).then((result) => {
        if (result.isConfirmed) {
            window.location.href = UrlRoot + "Account/FormLogin";
        }
    }).catch((error) => {
        console.error(error);
    })
}





