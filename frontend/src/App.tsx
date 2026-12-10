import { BrowserRouter, Route, Routes } from 'react-router-dom'

import { PublicLayout } from './app/PublicLayout'

import { accountRoutes } from './features/account/AccountRoutes'
import { AuthBootstrap } from './features/account/components/AuthBootstrap'

import { bookingRoutes } from './features/booking/BookingRoutes'
import { paymentRoutes } from './features/payment/PaymentRoutes'

import { promotionDefinitionRoutes } from './features/promotion/definition/PromotionDefinitionRoutes'

import { vehicleRoutes } from './features/vehicle/VehicleRoutes'
import { HomePage } from './features/vehicle/pages/HomePage'

import { PendingFeaturePage } from './shared/components/PendingFeaturePage'

import { statisticsRoutes } from './features/statistics/StatisticsRoutes'

function App() {
  return (
    <BrowserRouter>
      <AuthBootstrap>
        <Routes>
          <Route element={<PublicLayout />}>
            <Route index element={<HomePage />} />

            {accountRoutes}
            {vehicleRoutes}
            {bookingRoutes}
            {paymentRoutes}
            {statisticsRoutes}
            {promotionDefinitionRoutes}

            <Route
              path="*"
              element={
                <PendingFeaturePage title="Không tìm thấy trang" />
              }
            />
          </Route>
        </Routes>
      </AuthBootstrap>
    </BrowserRouter>
  )
}

export default App