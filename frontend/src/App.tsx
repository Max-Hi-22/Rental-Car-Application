import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { accountRoutes } from './features/account/AccountRoutes'
import { AuthBootstrap } from './features/account/components/AuthBootstrap'
import { PublicLayout } from './app/PublicLayout'
import { HomePage } from './features/vehicle/pages/HomePage'
import { PendingFeaturePage } from './shared/components/PendingFeaturePage'
import { bookingRoutes } from './features/booking/BookingRoutes'
import { promotionDefinitionRoutes } from './features/promotion/definition/PromotionDefinitionRoutes'


function App() {
  return (
    <BrowserRouter>
      <AuthBootstrap>
      <Routes>
        <Route element={<PublicLayout />}>
          {bookingRoutes}
          {promotionDefinitionRoutes}
          <Route index element={<HomePage />} />
          <Route path="vehicles" element={<PendingFeaturePage title="Tìm xe" />} />
          {accountRoutes}
          <Route path="*" element={<PendingFeaturePage title="Không tìm thấy trang" />} />
        </Route>
      </Routes>
      </AuthBootstrap>
    </BrowserRouter>
  )
}

export default App
