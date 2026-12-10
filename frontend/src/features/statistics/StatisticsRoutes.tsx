
import { Route } from 'react-router-dom'
import { OwnerStatisticsPage } from './pages/OwnerStatisticsPage'

export const statisticsRoutes = (
    <Route
        path="owner/statistics"
        element={<OwnerStatisticsPage />}
    />
)
