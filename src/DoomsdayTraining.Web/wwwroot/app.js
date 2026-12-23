const systemTheme = matchMedia('(prefers-color-scheme: dark)');
let preference = 'system';
try { preference = localStorage.getItem('doomsday.theme') || 'system'; } catch { }
let layout;

function applyTheme() {
    const dark = preference === 'dark' || (preference === 'system' && systemTheme.matches);
    document.documentElement.style.colorScheme = dark ? 'dark' : 'light';
    document.documentElement.classList.toggle('dark', dark);
    document.querySelector('meta[name=theme-color]').content = dark ? '#151e32' : '#ffffff';
    return dark;
}

applyTheme();
systemTheme.addEventListener('change', () => {
    if (preference === 'system') {
        const dark = applyTheme();
        layout?.invokeMethodAsync('SystemThemeChanged', dark);
    }
});
window.addEventListener('online', () => layout?.invokeMethodAsync('Reconnected'));

let installPrompt;
window.addEventListener('beforeinstallprompt', event => {
    event.preventDefault();
    installPrompt = event;
});
window.doomsday = {
    connect(ref) { layout = ref; return preference; },
    applyTheme,
    selectTheme(value) {
        preference = value;
        try { localStorage.setItem('doomsday.theme', preference); } catch { }
        return applyTheme();
    },
    standalone: () => matchMedia('(display-mode: standalone)').matches || navigator.standalone === true,
    async install() {
        if (!installPrompt) return 'help';
        const prompt = installPrompt;
        installPrompt = null;
        await prompt.prompt();
        return (await prompt.userChoice).outcome;
    }
};

if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/service-worker.js', { updateViaCache: 'none' })
        .catch(error => console.warn('Kunde inte aktivera offlineläget.', error));
}
