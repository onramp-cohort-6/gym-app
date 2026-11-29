export default interface TokenProvider {
    getToken(): string | null
    setToken(token: string | null): void
    onUnauthorized(): void
}
