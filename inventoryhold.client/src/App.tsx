import { InventoryDashboard } from './components/InventoryDashboard.tsx'
import { CreateHoldForm } from './components/CreateHoldForm.tsx'
import { ActiveHoldsList } from './components/ActiveHoldsList.tsx'

function App() {
  return (
    <div className="app">
      <header className="app-header">
        <h1>Inventory Hold Manager</h1>
        <p className="subtitle">Reserve stock, track holds, manage releases</p>
      </header>

      <main className="app-main">
        <div className="top-section">
          <InventoryDashboard />
          <CreateHoldForm />
        </div>
        <ActiveHoldsList />
      </main>
    </div>
  )
}

export default App
