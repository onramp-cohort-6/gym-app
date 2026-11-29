import { BrowserRouter } from 'react-router-dom'
import Theme from '@/kit/template/Theme'
import Layout from '@/features/auth/layouts'
import { AuthProvider } from '@/auth'
import Views from '@/features'

function App() {
    return (
        <Theme>
            <BrowserRouter>
                <AuthProvider>
                    <Layout>
                        <Views />
                    </Layout>
                </AuthProvider>
            </BrowserRouter>
        </Theme>
    )
}

export default App
