import { Route } from 'react-router-dom'
import { VehicleSearchPage, VehiclePublicDetailPage } from './pages/VehiclePublicPages'
import { VehicleManagementList, VehicleManagementDetail, VehicleFormPage } from './pages/VehicleManagementPages'
export const vehicleRoutes = <>
  <Route path="vehicles" element={<VehicleSearchPage/>}/>
  <Route path="vehicles/:vehicleId" element={<VehiclePublicDetailPage/>}/>
  <Route path="owner/vehicles" element={<VehicleManagementList key="owner" view="owner"/>}/>
  <Route path="owner/vehicles/new" element={<VehicleFormPage/>}/>
  <Route path="owner/vehicles/:vehicleId" element={<VehicleManagementDetail key="owner" view="owner"/>}/>
  <Route path="owner/vehicles/:vehicleId/edit" element={<VehicleFormPage/>}/>
  <Route path="admin/vehicles" element={<VehicleManagementList key="admin" view="admin"/>}/>
  <Route path="admin/vehicles/:vehicleId" element={<VehicleManagementDetail key="admin" view="admin"/>}/>
</>
