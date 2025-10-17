class LabAPI {
    constructor() {
        this.apiBase = "https://localhost:7002/api";
        this.authToken = localStorage.getItem('authToken') || "";
        this.usuarioId = parseInt(localStorage.getItem('usuarioId')) || 0;
        this.usuarioNombre = localStorage.getItem('usuarioNombre') || "";
    }

    // Set authentication
    setAuth(token, userId, nombre) {
        this.authToken = token;
        this.usuarioId = userId;
        this.usuarioNombre = nombre;
        localStorage.setItem('authToken', token);
        localStorage.setItem('usuarioId', userId);
        localStorage.setItem('usuarioNombre', nombre);
    }

    // Clear authentication
    clearAuth() {
        this.authToken = "";
        this.usuarioId = 0;
        this.usuarioNombre = "";
        localStorage.removeItem('authToken');
        localStorage.removeItem('usuarioId');
        localStorage.removeItem('usuarioNombre');
    }

    // Common fetch method with auth
    async fetchWithAuth(url, options = {}) {
        const headers = {
            'Content-Type': 'application/json',
            ...options.headers
        };

        if (this.authToken) {
            headers['Authorization'] = `Bearer ${this.authToken}`;
        }

        try {
            console.log(`🔍 [API] Fetching: ${this.apiBase}${url}`); // Debug log
            const response = await fetch(`${this.apiBase}${url}`, {
                ...options,
                headers
            });

            console.log(`🔍 [API] Response status: ${response.status}`); // Debug log

            if (response.status === 401) {
                this.clearAuth();
                window.location.href = 'laboratorio.html';
                return null;
            }

            if (!response.ok) {
                // Si no es OK, intentar leer el error pero no fallar si no hay JSON
                try {
                    const error = await response.json();
                    throw new Error(error.message || `Error ${response.status} en la solicitud`);
                } catch (e) {
                    throw new Error(`Error ${response.status}: ${response.statusText}`);
                }
            }

            // For DELETE requests that return 204 No Content
            if (response.status === 204) {
                return true;
            }

            return await response.json();
        } catch (error) {
            console.error('API Error:', error);
            throw error;
        }
    }

    // -------------------- AUTH --------------------
    async login(username, password) {
        try {
            const data = await this.fetchWithAuth('/integration/AuthIntegration/login', {  // 👈 CORREGIDO
                method: 'POST',
                body: JSON.stringify({ usuario: username, password })
            });

            if (data && data.token) {
                this.setAuth(data.token, data.usuarioId, data.nombre || username);
                return data;
            }
            throw new Error('Credenciales inválidas');
        } catch (error) {
            throw new Error(error.message || 'Error al iniciar sesión');
        }
    }

    // -------------------- PACIENTES --------------------
    async getPacientes(filtro = '') {
        return this.fetchWithAuth(`/integration/PacientesIntegration?filtro=${encodeURIComponent(filtro)}`);  // 👈 CORREGIDO
    }

    async getPaciente(id) {
        return this.fetchWithAuth(`/integration/PacientesIntegration/${id}`);  // 👈 CORREGIDO
    }

    async createPaciente(paciente) {
        return this.fetchWithAuth('/integration/PacientesIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify(paciente)
        });
    }

    async updatePaciente(id, paciente) {
        return this.fetchWithAuth(`/integration/PacientesIntegration/${id}`, {  // 👈 CORREGIDO
            method: 'PUT',
            body: JSON.stringify(paciente)
        });
    }

    async deletePaciente(id) {
        return this.fetchWithAuth(`/integration/PacientesIntegration/${id}`, {  // 👈 CORREGIDO
            method: 'DELETE'
        });
    }

    // -------------------- ORDENES --------------------
    async getOrdenes() {
        return this.fetchWithAuth('/integration/OrdenesIntegration');  // 👈 CORREGIDO
    }

    async getOrden(id) {
        return this.fetchWithAuth(`/integration/OrdenesIntegration/${id}`);  // 👈 CORREGIDO
    }

    async createOrden(orden) {
        return this.fetchWithAuth('/integration/OrdenesIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify({
                ...orden,
                usuarioId: this.usuarioId
            })
        });
    }

    async updateEstadoOrden(id, estado) {
        return this.fetchWithAuth(`/integration/OrdenesIntegration/${id}/estado`, {  // 👈 CORREGIDO
            method: 'PUT',
            body: JSON.stringify({ estado })
        });
    }

    // -------------------- MUESTRAS --------------------
    async getMuestras() {
        return this.fetchWithAuth('/integration/MuestrasIntegration');  // 👈 CORREGIDO
    }

    async getMuestrasPorOrden(ordenId) {
        return this.fetchWithAuth(`/integration/MuestrasIntegration/por-orden/${ordenId}`);  // 👈 CORREGIDO
    }

    async createMuestra(muestra) {
        return this.fetchWithAuth('/integration/MuestrasIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify(muestra)
        });
    }

    // -------------------- PRUEBAS --------------------
    async getPruebas() {
        return this.fetchWithAuth('/integration/PruebasIntegration');  // 👈 CORREGIDO
    }

    async getPrueba(id) {
        return this.fetchWithAuth(`/integration/PruebasIntegration/${id}`);  // 👈 CORREGIDO
    }

    async createPrueba(prueba) {
        return this.fetchWithAuth('/integration/PruebasIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify(prueba)
        });
    }

    async updatePrueba(id, prueba) {
        return this.fetchWithAuth(`/integration/PruebasIntegration/${id}`, {  // 👈 CORREGIDO
            method: 'PUT',
            body: JSON.stringify(prueba)
        });
    }

    async deletePrueba(id) {
        return this.fetchWithAuth(`/integration/PruebasIntegration/${id}`, {  // 👈 CORREGIDO
            method: 'DELETE'
        });
    }

    // -------------------- RESULTADOS --------------------
    async getResultadosPorOrden(ordenId) {
        return this.fetchWithAuth(`/integration/ResultadosIntegration/por-orden/${ordenId}`);  // 👈 CORREGIDO
    }

    async createResultado(resultado) {
        return this.fetchWithAuth('/integration/ResultadosIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify(resultado)
        });
    }

    // -------------------- USUARIOS --------------------
    async createUsuario(usuario) {
        return this.fetchWithAuth('/integration/UsuariosIntegration', {  // 👈 CORREGIDO
            method: 'POST',
            body: JSON.stringify(usuario)
        });
    }
}

// Create a singleton instance
const api = new LabAPI();

// Export the API instance
window.api = api;