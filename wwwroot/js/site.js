// Persist Light / Dark Cockpit Theme
(function () {
    const saved = localStorage.getItem('ej-theme') || 'light';
    document.documentElement.setAttribute('data-theme', saved);
    updateThemeLabel(saved);
})();

function toggleCockpitTheme() {
    const root = document.documentElement;
    const next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    root.setAttribute('data-theme', next);
    localStorage.setItem('ej-theme', next);
    updateThemeLabel(next);
}

function updateThemeLabel(theme) {
    const lbl = document.getElementById('themeLabel');
    if (lbl) lbl.textContent = theme === 'dark' ? 'DAYLIGHT' : 'COCKPIT';
}

function toggleRail() {
    document.getElementById('ejRail').classList.toggle('open');
}

// Global TempData Alert Toast Hook
document.addEventListener('DOMContentLoaded', function () {

    if (successMsg) {
        Swal.fire({
            toast: true,
            position: 'top-end',
            icon: 'success',
            title: successMsg,
            showConfirmButton: false,
            timer: 3600,
            timerProgressBar: true
        });
    }
    if (errorMsg) {
        Swal.fire({
            icon: 'error',
            title: 'Operation Blocked',
            text: errorMsg,
            confirmButtonColor: '#D72626'
        });
    }
});