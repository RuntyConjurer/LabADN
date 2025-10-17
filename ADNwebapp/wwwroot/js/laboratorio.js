document.addEventListener('DOMContentLoaded', function () {
    const loginForm = document.getElementById('loginForm');
    const loginSection = document.getElementById('loginSection');
    const mainContent = document.getElementById('mainContent');
    const logoutBtn = document.getElementById('logoutBtn');
    const usernameSpan = document.getElementById('username');

    // Verificar si ya hay una sesión activa
    if (api.authToken) {
        showMainContent();
    } else {
        showLogin();
    }

    // Manejar el envío del formulario de login
    if (loginForm) {
        loginForm.addEventListener('submit', async function (e) {
            e.preventDefault();

            const user = document.getElementById('user').value.trim();
            const pass = document.getElementById('pass').value;
            const loginAlert = document.getElementById('loginAlert');

            if (!user || !pass) {
                showAlert(loginAlert, 'Por favor ingrese usuario y contraseña', 'danger');
                return;
            }

            try {
                showAlert(loginAlert, 'Iniciando sesión...', 'info');
                await api.login(user, pass);
                showMainContent();
            } catch (error) {
                showAlert(loginAlert, 'Usuario o contraseña incorrectos', 'danger');
                console.error('Login error:', error);
            }
        });
    }

    // Manejar el cierre de sesión
    if (logoutBtn) {
        logoutBtn.addEventListener('click', function () {
            api.clearAuth();
            showLogin();
        });
    }

    // Mostrar sección de login
    function showLogin() {
        if (loginSection) loginSection.classList.remove('d-none');
        if (mainContent) mainContent.classList.add('d-none');
    }

    // Mostrar contenido principal
    function showMainContent() {
        if (loginSection) loginSection.classList.add('d-none');
        if (mainContent) mainContent.classList.remove('d-none');
        if (usernameSpan && api.usuarioNombre) {
            usernameSpan.textContent = api.usuarioNombre;
        }
        // Aquí podrías cargar datos iniciales del dashboard
    }

    // Función auxiliar para mostrar alertas
    function showAlert(container, message, type) {
        if (!container) return;

        container.textContent = message;
        container.className = `alert alert-${type} d-block`;

        // Ocultar la alerta después de 5 segundos
        setTimeout(() => {
            container.className = 'alert d-none';
        }, 5000);
    }

    // Navegación entre secciones
    document.querySelectorAll('[data-section]').forEach(link => {
        link.addEventListener('click', function (e) {
            e.preventDefault();
            const section = this.getAttribute('data-section');
            showSection(section);
        });
    });

    function showSection(sectionId) {
        // Ocultar todas las secciones
        document.querySelectorAll('.section-content').forEach(section => {
            section.classList.add('d-none');
        });

        // Mostrar la sección seleccionada
        const targetSection = document.getElementById(`${sectionId}Section`);
        if (targetSection) {
            targetSection.classList.remove('d-none');
            document.getElementById('sectionTitle').textContent =
                document.querySelector(`[data-section="${sectionId}"]`).textContent.trim();
        }
    }
});
