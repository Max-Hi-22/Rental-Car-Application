import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { PublicLayout } from './app/PublicLayout'
import { HomePage } from './features/vehicle/pages/HomePage'
import { PendingFeaturePage } from './shared/components/PendingFeaturePage'
import { bookingRoutes } from './features/booking/BookingRoutes'
import { vehicleRoutes } from './features/vehicle/VehicleRoutes'
import { promotionDefinitionRoutes } from './features/promotion/definition/PromotionDefinitionRoutes'


function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<PublicLayout />}>
          {bookingRoutes}
          {promotionDefinitionRoutes}
          <Route index element={<HomePage />} />
          {vehicleRoutes}
          <Route path="login" element={<PendingFeaturePage title="Đăng nhập" />} />
          <Route path="register" element={<PendingFeaturePage title="Đăng ký" />} />
          <Route path="*" element={<PendingFeaturePage title="Không tìm thấy trang" />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}

export default App
